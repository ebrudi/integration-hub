namespace IntegrationHub.Domain;
public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Origin { get; set; } = "Message";
    public Guid? WorkflowExecutionId { get; set; }
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
    public string Source { get; set; } = "";
    public string Target { get; set; } = "";
    public string SourceFormat { get; set; } = "";
    public string TargetFormat { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long DurationMs { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }
    public string Payload { get; set; } = "";
    public string? Output { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public Guid? MappingId { get; set; }
    public bool SendToErp { get; set; }
    public bool AsyncProcessing { get; set; }
    public int DispatchGeneration { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public List<MessageEvent> History { get; set; } = [];
}

public class MessageEvent
{
    public long Id { get; set; }
    public Guid MessageId { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
    public string Status { get; set; } = "";
    public string Detail { get; set; } = "";
}

public class Mapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Version { get; set; } = 1;
    public string RulesJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Partner
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string MessageTypes { get; set; } = "XML,JSON,CSV";
    public Guid? MappingId { get; set; }
    public Guid? WorkflowId { get; set; }
    public string ConnectionProfile { get; set; } = "local-erp-orders";
}

public class AuditEntry
{
    public long Id { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string Resource { get; set; } = "";
}

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Viewer";
    public bool IsActive { get; set; } = true;
    public bool IsDevelopmentDemo { get; set; }
    public int SecurityVersion { get; set; }
}
