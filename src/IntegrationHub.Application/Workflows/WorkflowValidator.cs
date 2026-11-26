namespace IntegrationHub.Application.Workflows;

public static class WorkflowValidator
{
    private static readonly Dictionary<string, string[]> ConfigKeys = new()
    {
        ["Start"] = [], ["ReceiveMessage"] = ["sourceFormat"], ["HttpRequest"] = ["connection", "method", "operation", "fileName", "pattern", "headers", "query"], ["Webhook"] = ["connection", "method"],
        ["Validate"] = ["requiredPaths", "schemaId"], ["Transform"] = ["targetFormat"], ["Mapping"] = ["mappingId"],
        ["Filter"] = ["path", "operator", "value"], ["Condition"] = ["path", "operator", "value"], ["Router"] = ["path"], ["Split"] = ["path"],
        ["Aggregate"] = [], ["Send"] = ["connection", "method"], ["Retry"] = ["maxAttempts"], ["ErrorHandler"] = [], ["End"] = []
    };
    public static WorkflowValidation Validate(WorkflowGraph? graph)
    {
        var errors = new List<WorkflowIssue>();
        void Error(string? id, string code, string message) => errors.Add(new(id, code, message));
        if (graph is null || string.IsNullOrWhiteSpace(graph.Name) || graph.Name.Length > 100 || graph.Name.Any(char.IsControl) || graph.Nodes is null || graph.Edges is null)
            return new(false, [new(null, "definition", "Name, nodes and edges are required; name maximum 100 characters.")]);
        if (graph.Nodes.Count is < 2 or > 32 || graph.Edges.Count > 64)
            return new(false, [new(null, "limits", "A workflow requires 2–32 nodes and at most 64 edges.")]);
        var nodes = new Dictionary<string, WorkflowNode>(StringComparer.Ordinal);
        foreach (var node in graph.Nodes)
        {
            if (node is null || string.IsNullOrWhiteSpace(node.Id) || node.Id.Length > 64 || node.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')) || !nodes.TryAdd(node.Id, node)) { Error(node?.Id, "id", "Node IDs must be unique ASCII letters/digits/hyphen/underscore (maximum 64)."); continue; }
            if (!WorkflowTypes.All.Contains(node.Type)) Error(node.Id, "type", "Unsupported node type.");
            if (ConfigKeys.TryGetValue(node.Type ?? "", out var keys) && node.Config?.Keys.Any(key => !keys.Contains(key)) == true) Error(node.Id, "config-key", "Unsupported configuration field; arbitrary URLs, credentials and code are forbidden.");
            if (!double.IsFinite(node.X) || !double.IsFinite(node.Y) || Math.Abs(node.X) > 10000 || Math.Abs(node.Y) > 10000) Error(node.Id, "position", "Node position is outside canvas bounds.");
            if (node.Config is { Count: > 16 } || node.Config?.Any(x => x.Key.Length > 64 || x.Value is null || x.Value.Length > 4000) == true) Error(node.Id, "config", "Configuration exceeds its limits.");
            if (node.Type == "Transform" && !new[] { "JSON", "XML", "CSV" }.Contains(node.Option("targetFormat", "JSON"))) Error(node.Id, "format", "Transform target must be JSON, XML or CSV.");
            if (node.Type == "Mapping" && !Guid.TryParse(node.Option("mappingId"), out _)) Error(node.Id, "mapping", "Select an immutable mapping ID.");
            if (node.Type == "Validate" && node.Option("schemaId") is { Length: > 0 } schemaId && !Guid.TryParse(schemaId, out _)) Error(node.Id, "schema", "Select an immutable schema version ID.");
            if (node.Type is "HttpRequest" or "Webhook" or "Send")
            {
                var connection = node.Option("connection", "local-erp-orders");
                var protocol = node.Type == "HttpRequest" && new[] { "local-http", "local-soap11", "local-soap12", "local-ftp", "local-sftp", "local-sftp-key" }.Contains(connection);
                if (!protocol && !new[] { "local-erp-orders", "local-erp-health" }.Contains(connection)) Error(node.Id, "connection", "Only configured local mock connection profiles are available.");
                if (!protocol && !new[] { "GET", "POST" }.Contains(node.Option("method", node.Type == "HttpRequest" ? "GET" : "POST"))) Error(node.Id, "method", "Only GET and POST are supported for the ERP profiles.");
                if (protocol)
                {
                    try { IntegrationHub.Application.Protocols.ProtocolPolicy.ValidateProfile(connection, ConnectorOptions(node)); }
                    catch (Exception ex) when (ex is ArgumentException or System.Text.Json.JsonException) { Error(node.Id, "connector", "Invalid bounded connector configuration."); }
                }
                else if (node.Config?.Keys.Any(x => x is "operation" or "fileName" or "pattern" or "headers" or "query") == true) Error(node.Id, "config-key", "Protocol options require a protocol profile.");
            }
            if (node.Type == "Retry" && (!int.TryParse(node.Option("maxAttempts", "3"), out var attempts) || attempts is < 1 or > 3)) Error(node.Id, "retry", "Retry attempts must be between 1 and 3.");
            if (node.Type is "Condition" or "Filter" or "Router" or "Split" && node.Option("path").Length > 200) Error(node.Id, "path", "Data path exceeds its limit.");
            if (node.Type == "ReceiveMessage" && node.Option("sourceFormat") is { Length: > 0 } sourceFormat && !new[] { "JSON", "XML", "CSV", "EDIFACT", "X12" }.Contains(sourceFormat)) Error(node.Id, "format", "Unsupported receive format.");
            if (node.Type is "Condition" or "Filter" && !new[] { "equals", "notEquals", "exists", "greaterThan" }.Contains(node.Option("operator", "equals"))) Error(node.Id, "predicate", "Unsupported predicate operator.");
            if (node.Type is "Condition" or "Filter" && node.Option("operator") == "greaterThan" && !decimal.TryParse(node.Option("value"), System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out _)) Error(node.Id, "predicate", "Numeric comparison requires an invariant decimal value.");
        }
        var starts = nodes.Values.Where(x => x.Type == "Start").ToList();
        if (starts.Count != 1) Error(null, "start", "Exactly one Start node is required.");
        if (!nodes.Values.Any(x => x.Type == "End")) Error(null, "end", "At least one End node is required.");
        var edgeKeys = new HashSet<string>();
        foreach (var edge in graph.Edges)
        {
            if (edge is null || string.IsNullOrWhiteSpace(edge.From) || string.IsNullOrWhiteSpace(edge.To) || !nodes.ContainsKey(edge.From) || !nodes.ContainsKey(edge.To)) { Error(null, "edge", "Every edge must reference existing nodes."); continue; }
            if (edge.From == edge.To || !edgeKeys.Add($"{edge.From}\0{edge.To}\0{edge.Label}")) Error(edge.From, "edge", "Self-connections and duplicate edges are forbidden.");
            if (edge.Label?.Length > 100) Error(edge.From, "edge-label", "Edge label maximum 100 characters.");
            if (nodes[edge.From].Type == "End" || nodes[edge.To].Type == "Start") Error(edge.From, "direction", "End cannot send and Start cannot receive connections.");
        }
        if (errors.Any(x => x.Code is "id" or "edge")) return new(false, errors);
        var visited = new HashSet<string>(); var active = new HashSet<string>();
        bool Visit(string id)
        {
            if (active.Contains(id)) return false;
            if (!visited.Add(id)) return true;
            active.Add(id);
            foreach (var edge in graph.Edges.Where(x => x.From == id)) if (!Visit(edge.To)) return false;
            active.Remove(id); return true;
        }
        foreach (var id in nodes.Keys) if (!Visit(id)) { Error(id, "cycle", "Cycles are forbidden; use the bounded Retry node."); break; }
        if (starts.Count == 1)
        {
            var reachable = new HashSet<string>(); var queue = new Queue<string>(); queue.Enqueue(starts[0].Id);
            while (queue.TryDequeue(out var id)) if (reachable.Add(id)) foreach (var edge in graph.Edges.Where(x => x.From == id)) queue.Enqueue(edge.To);
            foreach (var id in nodes.Keys.Except(reachable)) Error(id, "unreachable", "Node is not reachable from Start.");
        }
        foreach (var node in nodes.Values)
        {
            var outgoing = graph.Edges.Where(x => x.From == node.Id).ToList();
            if (node.Type != "End" && outgoing.Count == 0) Error(node.Id, "dead-end", "Every non-End node requires an outgoing connection.");
            if (node.Type == "Condition" && (!outgoing.Any(x => x.Label == "true") || !outgoing.Any(x => x.Label == "false"))) Error(node.Id, "branches", "Condition requires true and false edges.");
            if (node.Type == "Router" && !outgoing.Any(x => x.Label == "default")) Error(node.Id, "branches", "Router requires a default edge.");
        }
        return new(errors.Count == 0, errors);
    }
    public static IntegrationHub.Application.Protocols.ConnectorRequest ConnectorOptions(WorkflowNode node, string? body = null)
    {
        Dictionary<string, string>? Dictionary(string key) => node.Option(key) is { Length: > 0 } json ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json) : null;
        return new(node.Option("operation", node.Option("method", "GET")), body, Headers: Dictionary("headers"), Query: Dictionary("query"), FileName: node.Option("fileName") is { Length: > 0 } file ? file : null, Pattern: node.Option("pattern") is { Length: > 0 } pattern ? pattern : null);
    }
}
