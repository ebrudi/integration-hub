namespace IntegrationHub.Domain;

// The unique dispatch identity survives redelivery, publisher restarts and operator reprocessing.
public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MessageId { get; set; }
    public int Generation { get; set; }
    public int Attempt { get; set; }
    public string Destination { get; set; } = "process";
    public string CorrelationId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }
    public int PublishAttempts { get; set; }
    public string? LastError { get; set; }
}
