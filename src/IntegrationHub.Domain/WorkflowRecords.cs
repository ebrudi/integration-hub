namespace IntegrationHub.Domain;

public sealed class WorkflowDefinitionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Version { get; set; }
    public string GraphJson { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WorkflowExecutionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkflowId { get; set; }
    public string Actor { get; set; } = "";
    public string Status { get; set; } = "Running";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public long DurationMs { get; set; }
    public string? Output { get; set; }
    public string ResultsJson { get; set; } = "[]";
}
