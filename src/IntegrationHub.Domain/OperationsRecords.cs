namespace IntegrationHub.Domain;

public sealed class RetentionSettingsRecord
{
    public int Id { get; set; } = 1;
    public int RetentionDays { get; set; } = 30;
}

public sealed class SchemaRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "JSON";
    public int Version { get; set; }
    public string Definition { get; set; } = "";
    public Guid? MappingId { get; set; }
    public Guid? WorkflowId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class ScheduleRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public Guid WorkflowId { get; set; }
    public string Kind { get; set; } = "Interval";
    public string Expression { get; set; } = "60";
    public string Timezone { get; set; } = "UTC";
    public bool IsEnabled { get; set; }
    public string Payload { get; set; } = "{}";
    public string SourceFormat { get; set; } = "JSON";
    public DateTimeOffset NextRunAt { get; set; }
    public DateTimeOffset? LastRunAt { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public string LastStatus { get; set; } = "Never";
}
public sealed class ScheduleRunRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ScheduleId { get; set; }
    public Guid? ExecutionId { get; set; }
    public string Status { get; set; } = "Running";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public long DurationMs { get; set; }
    public string? Error { get; set; }
}
