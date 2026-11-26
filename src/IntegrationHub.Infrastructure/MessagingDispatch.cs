using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure;

public sealed record DispatchEnvelope(Guid MessageId, int Generation, int Attempt);

public static class MessagingDispatch
{
    public const int MaximumAttempts = 3;
    public static void Enqueue(HubDbContext db, Message message, string destination = "process")
    {
        if (message.Origin != "Message") throw new ArgumentException("Workflow execution records cannot be enqueued as messages.");
        db.Outbox.Add(new()
        {
        MessageId = message.Id, Generation = message.DispatchGeneration,
        Attempt = message.Attempts + 1, Destination = destination, CorrelationId = message.CorrelationId
        });
    }

    public static async Task<bool> Reprocess(HubDbContext db, Guid id, string? payload, string actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Messages\" WHERE \"Id\"={id} FOR UPDATE", ct);
        var message = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (message == null || message.Origin != "Message" || !message.AsyncProcessing || message.Status is not ("Failed" or "DeadLettered")) return false;
        message.DispatchGeneration++;
        message.Attempts = 0;
        message.Status = "Pending";
        message.Error = null;
        message.NextAttemptAt = null;
        if (payload != null) message.Payload = payload;
        message.History.Add(new() { Status = "Pending", Detail = "Operator requested reprocessing; new dispatch generation." });
        db.Audit.Add(new() { Actor = actor, Action = "MessageReprocess", Resource = id.ToString() });
        Enqueue(db, message);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
