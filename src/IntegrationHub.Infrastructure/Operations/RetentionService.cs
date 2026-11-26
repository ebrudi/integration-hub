using IntegrationHub.Application.Operations;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure.Operations;

public sealed record RetentionCandidate(Guid Id, DateTimeOffset At, string Status, string Kind);
public sealed record RetentionPreview(Guid PlanId, string ApprovalToken, DateTimeOffset ExpiresAt, DateTimeOffset Cutoff, int RetentionDays, int BatchLimit, IReadOnlyList<RetentionCandidate> Candidates, string Mode = "ManualContentErasure", bool DryRun = true);
public sealed record RetentionResult(Guid PlanId, int MessagesErased, int ExecutionsErased, int HistoryRowsDeleted, int Skipped, bool DryRun = false);

/// <summary>Logical erasure retains stable IDs/idempotency keys and audit; no automatic sweep exists.</summary>
public sealed class RetentionService(HubDbContext db, RetentionPlanSigner signer)
{
    public const string ErasedPayload = "[content erased by approved retention policy]";
    public const string Confirmation = "ERASE APPROVED CONTENT";
    public async Task<RetentionPreview> Preview(string actor, int batchLimit, CancellationToken ct)
    {
        if (batchLimit is < 1 or > 50) throw new ArgumentException("Retention batch must be 1..50 records.");
        var days = await db.Database.SqlQuery<int>($"SELECT \"RetentionDays\" AS \"Value\" FROM \"RetentionSettings\" WHERE \"Id\"=1").SingleAsync(ct);
        var cutoff = DateTimeOffset.UtcNow.AddDays(-days); var expires = DateTimeOffset.UtcNow.AddMinutes(10);
        var messages = await db.Messages.AsNoTracking().Where(x => x.Status == "Successful" && x.CreatedAt < cutoff && x.Payload != ErasedPayload && !db.Outbox.Any(o => o.MessageId == x.Id && o.PublishedAt == null)).OrderBy(x => x.CreatedAt).Take(batchLimit).Select(x => new RetentionCandidate(x.Id, x.CreatedAt, x.Status, "MessageContent")).ToListAsync(ct);
        var executions = await db.Database.SqlQuery<ExecutionCandidate>($"SELECT \"Id\",\"StartedAt\",\"Status\" FROM \"WorkflowExecutions\" WHERE \"StartedAt\" < {cutoff} AND \"Status\" IN ('Completed','Failed','Cancelled','TimedOut','Interrupted') AND (\"Output\" IS NOT NULL OR \"ResultsJson\" <> '[]') ORDER BY \"StartedAt\" LIMIT {batchLimit - messages.Count}").ToListAsync(ct);
        var plan = new RetentionPlan(Guid.NewGuid(), actor, days, batchLimit, cutoff, expires, messages.Select(x => x.Id).ToArray(), executions.Select(x => x.Id).ToArray());
        await Audit(actor, "RetentionPreview", plan.Id.ToString(), ct);
        return new(plan.Id, signer.Protect(plan), expires, cutoff, days, batchLimit, messages.Concat(executions.Select(x => new RetentionCandidate(x.Id, x.StartedAt, x.Status, "WorkflowContent"))).ToList());
    }
    public async Task<RetentionResult> Execute(string actor, string approvalToken, string confirmation, bool executionEnabled, CancellationToken ct)
    {
        if (!executionEnabled) throw new InvalidOperationException("Retention execution is disabled; dry-run is available.");
        if (confirmation != Confirmation) throw new ArgumentException("Explicit retention confirmation required.");
        var plan = signer.Unprotect(approvalToken, actor, DateTimeOffset.UtcNow);
        await Audit(actor, "RetentionExecutionRequested", plan.Id.ToString(), ct);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct); budget.CancelAfter(TimeSpan.FromSeconds(10)); var token = budget.Token;
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"retention:" + plan.Id},0))", token);
        if (plan.ExpiresAt <= DateTimeOffset.UtcNow) throw new InvalidOperationException("Retention approval expired; create a new dry-run.");
        if (await db.Audit.AnyAsync(x => x.Action == "RetentionApplied" && x.Resource == plan.Id.ToString(), token)) throw new InvalidOperationException("Retention approval already consumed.");
        var days = await db.Database.SqlQuery<int>($"SELECT \"RetentionDays\" AS \"Value\" FROM \"RetentionSettings\" WHERE \"Id\"=1 FOR UPDATE").SingleAsync(token);
        if (days != plan.RetentionDays) throw new InvalidOperationException("Retention policy changed; create a new dry-run.");
        var messages = await db.Messages.FromSqlInterpolated($"SELECT * FROM \"Messages\" m WHERE m.\"Id\" = ANY({plan.MessageIds}) AND m.\"Status\"='Successful' AND m.\"CreatedAt\" < {plan.Cutoff} AND m.\"Payload\" <> {ErasedPayload} AND NOT EXISTS(SELECT 1 FROM \"Outbox\" o WHERE o.\"MessageId\"=m.\"Id\" AND o.\"PublishedAt\" IS NULL) FOR UPDATE SKIP LOCKED").ToListAsync(token);
        var histories = 0;
        foreach (var message in messages)
        {
            histories += await db.MessageEvents.Where(x => x.MessageId == message.Id).ExecuteDeleteAsync(token);
            message.Payload = ErasedPayload; message.Output = null; message.Error = null;
            db.MessageEvents.Add(new() { MessageId = message.Id, Status = "RetentionApplied", Detail = "Content erased by an explicitly approved retention batch." });
            await Audit(actor, "RetentionMessageErased", message.Id.ToString(), token);
        }
        var executions = await db.Database.SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM \"WorkflowExecutions\" WHERE \"Id\"=ANY({plan.ExecutionIds}) AND \"StartedAt\" < {plan.Cutoff} AND \"Status\" IN ('Completed','Failed','Cancelled','TimedOut','Interrupted') AND (\"Output\" IS NOT NULL OR \"ResultsJson\" <> '[]') FOR UPDATE SKIP LOCKED").ToListAsync(token);
        foreach (var id in executions)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"WorkflowExecutions\" SET \"Output\"=NULL,\"ResultsJson\"='[]' WHERE \"Id\"={id}", token);
            await Audit(actor, "RetentionExecutionErased", id.ToString(), token);
        }
        await db.SaveChangesAsync(token); await Audit(actor, "RetentionApplied", plan.Id.ToString(), token); await tx.CommitAsync(token);
        return new(plan.Id, messages.Count, executions.Count, histories, plan.MessageIds.Length + plan.ExecutionIds.Length - messages.Count - executions.Count);
    }
    private Task<int> Audit(string actor, string action, string resource, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{actor},{action},{resource})", ct);
    private sealed record ExecutionCandidate(Guid Id, DateTimeOffset StartedAt, string Status);
}
