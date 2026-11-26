using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;
using System.Text.Json.Nodes;

namespace IntegrationHub.UnitTests;

public class WorkflowEngineTests
{
    readonly WorkflowEngine engine = new(new TransformationEngine());
    static WorkflowNode N(string id, string type, params (string Key, string Value)[] options) => new(id, type, Config: options.ToDictionary(o => o.Key, o => o.Value));
    static WorkflowGraph Linear(params WorkflowNode[] middle)
    {
        var nodes = new[] { N("start", "Start") }.Concat(middle).Append(N("end", "End")).ToList();
        return new("Synthetic workflow", nodes, nodes.Zip(nodes.Skip(1), (a, b) => new WorkflowEdge(a.Id, b.Id)).ToList());
    }
    static WorkflowGraph Branch(params WorkflowNode[] middle) => new("Synthetic branch", new[] { N("start", "Start") }.Concat(middle).Append(N("end", "End")).ToList(), []);
    static WorkflowValue Json(string value = "{}") => new(value, "JSON");
    sealed class Runtime : IWorkflowRuntime
    {
        public readonly List<(string Connection, string Method, string Body, string Key)> Sends = [];
        public readonly List<Guid> Mappings = [];
        public IReadOnlyList<MappingRule> Rules = [new("name", "buyer", "uppercase")];
        public int Failures;
        public string Response = "{\"healthy\":true}";
        public Action<CancellationToken>? OnSend;
        public Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken ct) { ct.ThrowIfCancellationRequested(); Mappings.Add(id); return Task.FromResult(Rules); }
        public Task<string> Send(string connection, string method, string body, string key, CancellationToken ct)
        {
            Sends.Add((connection, method, body, key)); OnSend?.Invoke(ct); ct.ThrowIfCancellationRequested();
            if (Failures-- > 0) throw new HttpRequestException("Synthetic delivery failure, no network");
            return Task.FromResult(Response);
        }
    }

    [Fact]
    public void SixteenNodeTypesAreExplicitlyKnown() => Assert.Equal(new[] { "Start", "ReceiveMessage", "HttpRequest", "Webhook", "Validate", "Transform", "Mapping", "Filter", "Condition", "Router", "Split", "Aggregate", "Send", "Retry", "ErrorHandler", "End" }, WorkflowTypes.All);

    [Fact]
    public async Task ReceiveValidateTransformAndMappingUseActualTransformationEngine()
    {
        var id = Guid.NewGuid(); var runtime = new Runtime();
        var graph = Linear(N("receive", "ReceiveMessage", ("sourceFormat", "XML")), N("validate", "Validate", ("requiredPaths", "order.name")), N("json", "Transform", ("targetFormat", "JSON")), N("map", "Mapping", ("mappingId", id.ToString())), N("xml", "Transform", ("targetFormat", "XML")));
        runtime.Rules = [new("order.name", "buyer", "uppercase")];
        var result = await engine.Run(graph, new("<order><name>Synthetic</name></order>", "XML"), runtime, "exec1");
        Assert.Equal("Completed", result.Status); Assert.Contains("SYNTHETIC", result.Output); Assert.Contains("<buyer>", result.Output);
        Assert.Equal(new[] { id }, runtime.Mappings); Assert.All(result.Results, r => Assert.Equal("Completed", r.Status));
    }

    [Fact]
    public async Task SplitConditionRoutesEachTokenAndAggregateJoinsOnlySelectedBranchValues()
    {
        var graph = Branch(N("split", "Split", ("path", "items")), N("condition", "Condition", ("path", "amount"), ("operator", "greaterThan"), ("value", "10")), N("high", "Mapping", ("mappingId", Guid.NewGuid().ToString())), N("low", "Mapping", ("mappingId", Guid.NewGuid().ToString())), N("aggregate", "Aggregate"));
        graph.Edges.AddRange([new("start", "split"), new("split", "condition"), new("condition", "high", "true"), new("condition", "low", "false"), new("high", "aggregate"), new("low", "aggregate"), new("aggregate", "end")]);
        var runtime = new Runtime { Rules = [new("amount", "amount", "number")] };
        var result = await engine.Run(graph, Json("{\"items\":[{\"amount\":20},{\"amount\":2},{\"amount\":30}]}"), runtime, "exec2");
        Assert.Equal("Completed", result.Status);
        var amounts = JsonNode.Parse(result.Output!)!.AsArray().Select(v => v!["amount"]!.GetValue<decimal>()).Order().ToArray();
        Assert.Equal(new decimal[] { 2, 20, 30 }, amounts); Assert.Equal(3, runtime.Mappings.Count);
        Assert.Equal(2, result.Results.Single(r => r.NodeId == "high").Attempts); Assert.Equal(1, result.Results.Single(r => r.NodeId == "low").Attempts);
    }

    [Theory]
    [InlineData("known", "specific", "fallback")]
    [InlineData("unknown", "fallback", "specific")]
    public async Task RouterChoosesExactLabelOrDefault(string value, string selected, string skipped)
    {
        var graph = Branch(N("router", "Router", ("path", "kind")), N("specific", "Validate"), N("fallback", "Validate"));
        graph.Edges.AddRange([new("start", "router"), new("router", "specific", "known"), new("router", "fallback", "default"), new("specific", "end"), new("fallback", "end")]);
        var result = await engine.Run(graph, Json(new JsonObject { ["kind"] = value }.ToJsonString()), new Runtime(), "router");
        Assert.Equal("Completed", result.Status); Assert.Equal("Completed", result.Results.Single(r => r.NodeId == selected).Status); Assert.Equal("Skipped", result.Results.Single(r => r.NodeId == skipped).Status);
    }

    [Theory]
    [InlineData("yes", "Completed", "Completed")]
    [InlineData("no", "Filtered", "Skipped")]
    public async Task FilterDropsUnmatchedValuesWithoutSending(string value, string filterStatus, string endStatus)
    {
        var runtime = new Runtime();
        var result = await engine.Run(Linear(N("filter", "Filter", ("path", "keep"), ("value", "yes")), N("send", "Send")), Json(new JsonObject { ["keep"] = value }.ToJsonString()), runtime, "filter");
        Assert.Equal("Completed", result.Status); Assert.Equal(filterStatus, result.Results.Single(r => r.NodeId == "filter").Status); Assert.Equal(endStatus, result.Results.Single(r => r.NodeId == "end").Status);
        Assert.Equal(value == "yes" ? 1 : 0, runtime.Sends.Count);
    }

    [Theory]
    [InlineData("Send", "POST")]
    [InlineData("Webhook", "POST")]
    [InlineData("HttpRequest", "GET")]
    public async Task BoundedRetryKeepsStableIdempotencyKeyAndActualMethod(string type, string method)
    {
        var runtime = new Runtime { Failures = 2 };
        var result = await engine.Run(Linear(N("retry", "Retry", ("maxAttempts", "3")), N("delivery", type)), Json(), runtime, "stable-execution");
        Assert.Equal("Completed", result.Status); Assert.Equal(3, runtime.Sends.Count);
        Assert.Single(runtime.Sends.Select(c => c.Key).Distinct()); Assert.Equal("stable-execution:delivery:1", runtime.Sends[0].Key); Assert.All(runtime.Sends, c => Assert.Equal(method, c.Method));
        Assert.Equal(3, result.Results.Single(r => r.NodeId == "delivery").Attempts);
        if (type == "HttpRequest") Assert.True(JsonNode.Parse(result.Output!)!["healthy"]!.GetValue<bool>());
    }

    [Fact]
    public async Task RetryExhaustionStopsAfterThreeAndRedactsTransportException()
    {
        var runtime = new Runtime { Failures = 20 };
        var result = await engine.Run(Linear(N("retry", "Retry"), N("send", "Send")), Json(), runtime, "exhaust");
        Assert.Equal("Failed", result.Status); Assert.Equal(3, runtime.Sends.Count);
        var send = result.Results.Single(r => r.NodeId == "send"); Assert.Equal("Configured local endpoint delivery failed.", send.Error); Assert.DoesNotContain("Synthetic delivery failure", send.Output);
        Assert.Equal("Skipped", result.Results.Single(r => r.NodeId == "end").Status);
    }

    [Fact]
    public async Task SplitDeliveryAssignsDistinctKeysToDistinctTokens()
    {
        var runtime = new Runtime();
        var result = await engine.Run(Linear(N("split", "Split", ("path", "items")), N("send", "Send"), N("join", "Aggregate")), Json("{\"items\":[1,2]}"), runtime, "split");
        Assert.Equal("Completed", result.Status); Assert.Equal(2, runtime.Sends.Select(s => s.Key).Distinct().Count());
    }

    [Fact]
    public async Task ErrorHandlerReceivesOnlyErrorEdgeAndRecordsFailure()
    {
        var graph = Branch(N("validate", "Validate", ("requiredPaths", "missing")), N("handler", "ErrorHandler"));
        graph.Edges.AddRange([new("start", "validate"), new("validate", "end"), new("validate", "handler", "error"), new("handler", "end")]);
        var result = await engine.Run(graph, Json(), new Runtime(), "error");
        Assert.Equal("Failed", result.Status); Assert.True(JsonNode.Parse(result.Output!)!["handled"]!.GetValue<bool>());
        Assert.Equal("validate", JsonNode.Parse(result.Output!)!["error"]!["nodeId"]!.GetValue<string>()); Assert.Contains("missing", result.Results.Single(r => r.NodeId == "validate").Error);
    }

    [Fact]
    public async Task InputFormatMismatchFailsBeforeSending()
    {
        var runtime = new Runtime();
        var result = await engine.Run(Linear(N("receive", "ReceiveMessage", ("sourceFormat", "XML")), N("send", "Send")), Json(), runtime, "mismatch");
        Assert.Equal("Failed", result.Status); Assert.Empty(runtime.Sends);
    }

    [Fact]
    public async Task SplitAndStepBudgetsFailWithBoundedSnapshots()
    {
        var tooMany = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 101).Select(i => (JsonNode?)JsonValue.Create(i)).ToArray()) };
        var rejected = await engine.Run(Linear(N("split", "Split", ("path", "items"))), Json(tooMany.ToJsonString()), new Runtime(), "split-budget");
        Assert.Equal("Failed", rejected.Status); Assert.Contains("at most 100", rejected.Results.Single(r => r.NodeId == "split").Error);
        var hundred = new JsonObject { ["items"] = new JsonArray(Enumerable.Range(0, 100).Select(i => (JsonNode?)JsonValue.Create(i)).ToArray()) };
        var exhausted = await engine.Run(Linear(N("split", "Split", ("path", "items")), N("validate", "Validate"), N("extra", "Validate")), Json(hundred.ToJsonString()), new Runtime(), "steps-budget");
        Assert.Equal("Failed", exhausted.Status); Assert.Contains(exhausted.Results, r => r.Error?.Contains("128") == true);
        Assert.All(exhausted.Results, r => { Assert.True(r.Input is null || r.Input.Length <= 4000); Assert.True(r.Output is null || r.Output.Length <= 4000); });
    }

    [Fact]
    public async Task RejectsOversizedInputAndRuntimeOutput()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => engine.Run(Linear(), Json(new string('x', TransformationEngine.MaxCharacters + 1)), new Runtime(), "oversized"));
        var result = await engine.Run(Linear(N("http", "HttpRequest")), Json(), new Runtime { Response = new string('x', 2_000_001) }, "oversized-response");
        Assert.Equal("Failed", result.Status); Assert.Contains("2 MB", result.Results.Single(r => r.NodeId == "http").Error);
    }

    [Fact]
    public async Task CancellationBeforeAndDuringDeliveryIsObservedWithoutFurtherSending()
    {
        using var before = new CancellationTokenSource(); before.Cancel(); var runtime = new Runtime();
        Assert.Equal("Cancelled", (await engine.Run(Linear(N("send", "Send")), Json(), runtime, "cancel-before", before.Token)).Status); Assert.Empty(runtime.Sends);
        using var during = new CancellationTokenSource(); runtime.OnSend = _ => during.Cancel();
        var result = await engine.Run(Linear(N("retry", "Retry"), N("send", "Send")), Json(), runtime, "cancel-during", during.Token);
        Assert.Equal("Cancelled", result.Status); Assert.Single(runtime.Sends); Assert.Equal("Failed", result.Results.Last().Status);
    }

    [Fact]
    public void RejectsCyclesUnreachableNoEndDuplicateAndDanglingNodes()
    {
        var cycle = Linear(N("a", "Validate"), N("b", "Validate")); cycle.Edges.Add(new("b", "a")); Assert.Contains(WorkflowValidator.Validate(cycle).Errors, e => e.Code == "cycle");
        var unreachable = Linear(); unreachable.Nodes.Add(N("unused", "End")); Assert.Contains(WorkflowValidator.Validate(unreachable).Errors, e => e.Code == "unreachable");
        var noEnd = Linear(); noEnd.Nodes[^1] = N("end", "Validate"); Assert.Contains(WorkflowValidator.Validate(noEnd).Errors, e => e.Code == "end");
        var duplicate = Linear(); duplicate.Nodes.Add(N("start", "Start")); Assert.Contains(WorkflowValidator.Validate(duplicate).Errors, e => e.Code == "id");
        var dangling = Linear(); dangling.Edges.Add(new("missing", "end")); Assert.Contains(WorkflowValidator.Validate(dangling).Errors, e => e.Code == "edge");
    }

    [Theory]
    [InlineData("Retry", "maxAttempts", "4", "retry")]
    [InlineData("Retry", "maxAttempts", "0", "retry")]
    [InlineData("Transform", "targetFormat", "EDI", "format")]
    [InlineData("Mapping", "mappingId", "untrusted", "mapping")]
    [InlineData("HttpRequest", "connection", "http://169.254.169.254/", "connection")]
    [InlineData("Webhook", "method", "DELETE", "method")]
    public void RejectsUnsupportedConfiguration(string type, string option, string value, string code) => Assert.Contains(WorkflowValidator.Validate(Linear(N("test", type, (option, value)))).Errors, e => e.Code == code);

    [Fact]
    public void RejectsMissingConditionAndRouterBranchesAndCanvasLimits()
    {
        Assert.Contains(WorkflowValidator.Validate(Linear(N("condition", "Condition"))).Errors, e => e.Code == "branches");
        Assert.Contains(WorkflowValidator.Validate(Linear(N("router", "Router"))).Errors, e => e.Code == "branches");
        var position = Linear(new WorkflowNode("bad", "Validate", double.PositiveInfinity)); Assert.Contains(WorkflowValidator.Validate(position).Errors, e => e.Code == "position");
        var excessive = Linear(Enumerable.Range(0, 31).Select(i => N($"n{i}", "Validate")).ToArray()); Assert.Contains(WorkflowValidator.Validate(excessive).Errors, e => e.Code == "limits");
    }

    [Theory]
    [InlineData("url", "http://169.254.169.254/latest/meta-data/")]
    [InlineData("password", "synthetic-secret")]
    [InlineData("code", "process.exit(1)")]
    [InlineData("headers", "Authorization: synthetic")]
    public async Task UnknownConnectionConfigurationIsRejectedBeforeRuntime(string key, string value)
    {
        var graph = Linear(N("send", "HttpRequest", (key, value))); var runtime = new Runtime();
        Assert.Contains(WorkflowValidator.Validate(graph).Errors, e => e.Code == "config-key");
        await Assert.ThrowsAsync<ArgumentException>(() => engine.Run(graph, Json(), runtime, "blocked"));
        Assert.Empty(runtime.Sends);
    }

    [Theory]
    [InlineData("Filter", "operator", "eval", "predicate")]
    [InlineData("ReceiveMessage", "sourceFormat", "EDI", "format")]
    [InlineData("Filter", "operator", "javascript", "predicate")]
    public void RejectsImpossibleRuntimeOptionsAtSaveTime(string type, string key, string value, string code) => Assert.Contains(WorkflowValidator.Validate(Linear(N("test", type, (key, value)))).Errors, e => e.Code == code);

    [Fact]
    public void SplitPathAndNumericPredicateBoundsAreValidatedBeforeExecution()
    {
        Assert.Contains(WorkflowValidator.Validate(Linear(N("split", "Split", ("path", new string('x', 201))))).Errors, e => e.Code == "path");
        Assert.Contains(WorkflowValidator.Validate(Linear(N("filter", "Filter", ("operator", "greaterThan"), ("value", "1,000")))).Errors, e => e.Code == "predicate");
        Assert.True(WorkflowValidator.Validate(Linear(N("filter", "Filter", ("operator", "greaterThan"), ("value", "-12.50")))).Valid);
    }

    [Theory]
    [InlineData("with:colon")]
    [InlineData("with space")]
    [InlineData("new\nline")]
    [InlineData("node\u00E9")]
    [InlineData("node/secret")]
    public void NodeIdentifiersAreSafeForStableIdempotencyKeys(string id) => Assert.Contains(WorkflowValidator.Validate(Linear(N(id, "Validate"))).Errors, e => e.Code == "id");

    [Fact]
    public void AcceptsBoundedAsciiIdentifiersAndRejectsControlCharactersInNames()
    {
        Assert.True(WorkflowValidator.Validate(Linear(N("safe_Node-123", "Validate"))).Valid);
        Assert.Contains(WorkflowValidator.Validate(Linear(N(new string('x', 65), "Validate"))).Errors, e => e.Code == "id");
        Assert.Contains(WorkflowValidator.Validate(Linear() with { Name = "Synthetic\r\nInjected" }).Errors, e => e.Code == "definition");
    }
}
