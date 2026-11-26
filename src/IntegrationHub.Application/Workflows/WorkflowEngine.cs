using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;

namespace IntegrationHub.Application.Workflows;

public sealed class WorkflowEngine(TransformationEngine transformations)
{
    private sealed record Token(WorkflowValue Value, int RetryAttempts = 1, string? Route = null);
    public async Task<WorkflowRunResult> Run(WorkflowGraph graph, WorkflowValue input, IWorkflowRuntime runtime, string executionKey, CancellationToken cancellationToken = default)
    {
        var validation = WorkflowValidator.Validate(graph);
        if (!validation.Valid) throw new ArgumentException(string.Join(" ", validation.Errors.Select(x => x.Message)));
        if (input.Body is null || input.Body.Length > TransformationEngine.MaxCharacters || !new[] { "JSON", "XML", "CSV", "EDIFACT", "X12" }.Contains(input.Format)) throw new ArgumentException("Supported source formats are JSON/XML/CSV/EDIFACT/X12; input maximum 1 MB.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var ct = timeout.Token;
        var inbox = graph.Nodes.ToDictionary(x => x.Id, _ => new List<Token>());
        var pending = graph.Nodes.ToDictionary(x => x.Id, x => graph.Edges.Count(e => e.To == x.Id));
        var queue = new Queue<WorkflowNode>(graph.Nodes.Where(x => pending[x.Id] == 0));
        var start = graph.Nodes.Single(x => x.Type == "Start"); inbox[start.Id].Add(new(input));
        var results = new List<WorkflowNodeResult>(); var ends = new List<Token>();
        var failed = false; var totalCharacters = 0; var steps = 0;
        while (queue.TryDequeue(out var node))
        {
            if (ct.IsCancellationRequested) return new(cancellationToken.IsCancellationRequested ? "Cancelled" : "TimedOut", null, results);
            var timer = Stopwatch.StartNew(); var received = inbox[node.Id];
            var output = new List<Token>(); var selectedLabels = new HashSet<string>();
            var state = received.Count == 0 ? "Skipped" : "Completed"; string? error = null; var attempts = 0; var tokenIndex = 0;
            try
            {
                if (received.Count > 100 || received.Sum(x => x.Value.Body.Length) > 2_000_000) throw new ArgumentException("Workflow node input exceeds 100 values or 2 MB.");
                if (received.Count > 0 && node.Type == "Aggregate")
                {
                    var array = new JsonArray(received.Select(t => transformations.Parse(t.Value.Body, t.Value.Format)?.DeepClone()).ToArray());
                    output.Add(new(new(array.ToJsonString(), "JSON"))); attempts = 1;
                }
                else foreach (var token in received)
                {
                    if (++steps > 128) throw new ArgumentException("Workflow execution step budget exceeded (128).");
                    ct.ThrowIfCancellationRequested(); attempts++; tokenIndex++;
                    var value = token.Value;
                    JsonNode? Document() => transformations.Parse(value.Body, value.Format);
                    switch (node.Type)
                    {
                        case "Start": case "ReceiveMessage": case "End":
                            if (node.Type == "ReceiveMessage" && node.Option("sourceFormat") is { Length: > 0 } expected && expected != value.Format) throw new ArgumentException("Received message format does not match workflow.");
                            output.Add(token); break;
                        case "Validate":
                            if (node.Option("schemaId") is { Length: > 0 } schemaId)
                            {
                                var schema = await runtime.GetSchema(Guid.Parse(schemaId), ct);
                                if (!IntegrationHub.Application.Operations.SchemaValidation.Validate(schema.Kind, schema.Definition, value.Body).Valid) throw new ArgumentException("Payload failed the selected immutable schema version.");
                            }
                            if (node.Option("requiredPaths").Length > 0 || node.Option("schemaId").Length == 0)
                            {
                                var document = Document();
                                foreach (var path in node.Option("requiredPaths").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                                    if (Read(document, path) is null) throw new ArgumentException($"Required workflow path missing: {path}");
                            }
                            output.Add(token); break;
                        case "Transform":
                            var source = value.Format is "EDIFACT" or "X12" ? IntegrationHub.Application.Edi.EdiCodec.ToJson(IntegrationHub.Application.Edi.EdiCodec.Parse(value.Body)) : value.Body;
                            output.Add(token with { Value = new(transformations.Transform(source, value.Format is "EDIFACT" or "X12" ? "JSON" : value.Format, node.Option("targetFormat", "JSON")), node.Option("targetFormat", "JSON")) }); break;
                        case "Mapping":
                            var rules = await runtime.GetMapping(Guid.Parse(node.Option("mappingId")), ct);
                            output.Add(token with { Value = new(transformations.Transform(value.Body, value.Format, "JSON", rules), "JSON") }); break;
                        case "Filter": case "Condition":
                            var matches = Predicate(Document(), node);
                            if (matches || node.Type == "Condition" || graph.Edges.Any(e => e.From == node.Id && e.Label == "false")) output.Add(token with { Route = matches ? "true" : "false" });
                            if (!matches && node.Type == "Filter") state = "Filtered";
                            break;
                        case "Router":
                            var route = Scalar(Read(Document(), node.Option("path")));
                            output.Add(token with { Route = graph.Edges.Any(e => e.From == node.Id && e.Label == route) ? route : "default" }); break;
                        case "Split":
                            var collection = Read(Document(), node.Option("path"));
                            if (collection is not JsonArray items || items.Count > 100) throw new ArgumentException("Split requires an array of at most 100 items.");
                            foreach (var item in items) output.Add(new(new(item?.ToJsonString() ?? "null", "JSON"), token.RetryAttempts));
                            break;
                        case "Retry": output.Add(token with { RetryAttempts = int.Parse(node.Option("maxAttempts", "3"), CultureInfo.InvariantCulture) }); break;
                        case "HttpRequest": case "Webhook": case "Send":
                            if (node.Type == "HttpRequest" && node.Option("connection") is "local-http" or "local-soap11" or "local-soap12" or "local-ftp" or "local-sftp" or "local-sftp-key")
                            {
                                var request = WorkflowValidator.ConnectorOptions(node, value.Body);
                                if (node.Option("connection") == "local-http" && request.Operation == "POST")
                                {
                                    var headers = new Dictionary<string, string>(request.Headers ?? [], StringComparer.OrdinalIgnoreCase);
                                    headers["Idempotency-Key"] = $"{executionKey}:{node.Id}:{tokenIndex}"; request = request with { Headers = headers };
                                }
                                WorkflowValue? connector = null;
                                for (var attempt = 1; attempt <= token.RetryAttempts; attempt++)
                                {
                                    try { connector = await runtime.ExecuteConnector(node.Option("connection"), request, ct); break; }
                                    catch (HttpRequestException) when (attempt < token.RetryAttempts) { attempts++; await Task.Delay(TimeSpan.FromMilliseconds(50 * Math.Pow(2, attempt - 1)), ct); }
                                }
                                output.Add(token with { Value = connector! }); break;
                            }
                            if (node.Type != "HttpRequest" && value.Format != "JSON") throw new ArgumentException("Local ERP delivery requires JSON.");
                            string? response = null;
                            for (var attempt = 1; attempt <= token.RetryAttempts; attempt++)
                            {
                                try { response = await runtime.Send(node.Option("connection", "local-erp-orders"), node.Option("method", node.Type == "HttpRequest" ? "GET" : "POST"), value.Body, $"{executionKey}:{node.Id}:{tokenIndex}", ct); break; }
                                catch (HttpRequestException) when (attempt < token.RetryAttempts) { attempts++; await Task.Delay(TimeSpan.FromMilliseconds(50 * Math.Pow(2, attempt - 1)), ct); }
                            }
                            output.Add(node.Type == "HttpRequest" ? token with { Value = new(response!, "JSON") } : token); break;
                        case "ErrorHandler":
                            output.Add(token with { Value = new(new JsonObject { ["handled"] = true, ["error"] = Document() }.ToJsonString(), "JSON") }); break;
                        default: throw new ArgumentException("Unsupported workflow node.");
                    }
                    foreach (var produced in output)
                        if (produced.Value.Body.Length > 2_000_000) throw new ArgumentException("Workflow output maximum 2 MB.");
                }
                totalCharacters += output.Sum(x => x.Value.Body.Length);
                if (totalCharacters > 8_000_000 || output.Count > 100) throw new ArgumentException("Workflow cumulative output budget exceeded.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            { state = "Failed"; error = "Execution cancelled or time budget exceeded."; output.Clear(); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed = true; state = "Failed"; error = ex is HttpRequestException ? "Configured local endpoint delivery failed." : ex is ArgumentException or System.Text.Json.JsonException or System.Xml.XmlException ? ex.Message : "Node execution failed.";
                output = [new(new(new JsonObject { ["nodeId"] = node.Id, ["message"] = error }.ToJsonString(), "JSON"))];
                selectedLabels.Clear(); selectedLabels.Add("error");
            }
            results.Add(new(node.Id, node.Type, state, attempts, timer.ElapsedMilliseconds, Snapshot(received), Snapshot(output), error));
            if (ct.IsCancellationRequested) return new(cancellationToken.IsCancellationRequested ? "Cancelled" : "TimedOut", null, results);
            if (node.Type == "End" && state != "Failed") ends.AddRange(output);
            foreach (var edge in graph.Edges.Where(e => e.From == node.Id))
            {
                var follow = state != "Skipped" && (selectedLabels.Count > 0 ? selectedLabels.Contains(edge.Label ?? "") : edge.Label != "error");
                if (follow)
                {
                    var routed = node.Type is "Condition" or "Router" or "Filter" && state != "Failed"
                        ? output.Where(t => t.Route == edge.Label || node.Type == "Filter" && t.Route == "true" && string.IsNullOrEmpty(edge.Label))
                        : output;
                    inbox[edge.To].AddRange(routed);
                }
                if (--pending[edge.To] == 0) queue.Enqueue(graph.Nodes.Single(x => x.Id == edge.To));
            }
        }
        if (ends.Count == 0 && !failed) return new("Completed", "[]", results);
        if (ends.Sum(x => x.Value.Body.Length) > 2_000_000) throw new ArgumentException("Workflow final output budget exceeded.");
        var final = ends.Count == 1 ? ends[0].Value.Body : new JsonArray(ends.Select(x => transformations.Parse(x.Value.Body, x.Value.Format)?.DeepClone()).ToArray()).ToJsonString();
        if (final.Length > 2_000_000) throw new ArgumentException("Workflow final output budget exceeded.");
        return new(failed ? "Failed" : "Completed", final, results);
    }

    private static string? Snapshot(List<Token> values)
    {
        if (values.Count == 0) return null;
        var text = new System.Text.StringBuilder(4000);
        foreach (var value in values) { if (text.Length > 0 && text.Length < 4000) text.Append('\n'); text.Append(WorkflowPayloadMask.Mask(value.Value.Body, 4000 - text.Length)); if (text.Length == 4000) break; }
        return text.ToString();
    }
    private static JsonNode? Read(JsonNode? node, string path)
    {
        if (path.Length > 200) throw new ArgumentException("Workflow path maximum 200 characters.");
        if (path.Length == 0) return node;
        foreach (var part in path.Split('.')) { if (node is JsonObject obj) node = obj[part]; else if (node is JsonArray array && int.TryParse(part, out var index) && index >= 0 && index < array.Count) node = array[index]; else return null; }
        return node;
    }
    private static string Scalar(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? "";
    private static bool Predicate(JsonNode? document, WorkflowNode node)
    {
        var value = Read(document, node.Option("path")); var expected = node.Option("value");
        return node.Option("operator", "equals") switch
        {
            "equals" => string.Equals(Scalar(value), expected, StringComparison.Ordinal),
            "notEquals" => !string.Equals(Scalar(value), expected, StringComparison.Ordinal),
            "exists" => value is not null,
            "greaterThan" => decimal.TryParse(Scalar(value), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var left) && decimal.TryParse(expected, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var right) && left > right,
            _ => throw new ArgumentException("Unsupported predicate operator.")
        };
    }
}
