using System.Text.Json;

namespace IntegrationHub.Application.Workflows;

public sealed record WorkflowNode(string Id, string Type, double X = 0, double Y = 0, Dictionary<string, string>? Config = null)
{
    public string Option(string name, string fallback = "") => Config?.GetValueOrDefault(name) ?? fallback;
}
public sealed record WorkflowEdge(string From, string To, string? Label = null);
public sealed record WorkflowGraph(string Name, List<WorkflowNode> Nodes, List<WorkflowEdge> Edges);
public sealed record WorkflowIssue(string? NodeId, string Code, string Message);
public sealed record WorkflowValidation(bool Valid, List<WorkflowIssue> Errors);
public sealed record WorkflowValue(string Body, string Format);
public sealed record WorkflowNodeResult(string NodeId, string Type, string Status, int Attempts, long DurationMs, string? Input, string? Output, string? Error);
public sealed record WorkflowRunResult(string Status, string? Output, List<WorkflowNodeResult> Results);

public interface IWorkflowRuntime
{
    Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken cancellationToken);
    Task<string> Send(string connection, string method, string body, string idempotencyKey, CancellationToken cancellationToken);
    Task<WorkflowValue> ExecuteConnector(string connection, IntegrationHub.Application.Protocols.ConnectorRequest request, CancellationToken cancellationToken) => throw new ArgumentException("Protocol adapters are unavailable in this runtime.");
    Task<(string Kind, string Definition)> GetSchema(Guid id, CancellationToken cancellationToken) => throw new ArgumentException("Schema registry is unavailable in this runtime.");
}

public static class WorkflowTypes
{
    public static readonly string[] All = ["Start", "ReceiveMessage", "HttpRequest", "Webhook", "Validate", "Transform", "Mapping", "Filter", "Condition", "Router", "Split", "Aggregate", "Send", "Retry", "ErrorHandler", "End"];
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 32 };
}
