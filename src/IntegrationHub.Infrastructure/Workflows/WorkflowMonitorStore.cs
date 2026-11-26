using System.Text.Json;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure.Workflows;

/// <summary>Durable observation of the engine, never an additional delivery/queue.</summary>
public static class WorkflowMonitorStore
{
    public static async Task Begin(WorkflowDbContext db, WorkflowExecutionRecord execution, WorkflowGraph graph, string payload, string sourceFormat, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Executions.Add(execution); await db.SaveChangesAsync(ct);
        var source = ("Workflow / " + graph.Name); if (source.Length > 100) source = source[..100];
        var targets = graph.Nodes.Where(x => x.Type is "Send" or "HttpRequest" or "Webhook").Select(x => x.Option("connection", "local-erp-orders")).Distinct().ToArray();
        var target = targets.Length == 1 ? targets[0] : "Workflow execution";
        var mappings = graph.Nodes.Where(x => x.Type == "Mapping").Select(x => Guid.Parse(x.Option("mappingId"))).Distinct().ToArray();
        Guid? mapping = mappings.Length == 1 ? mappings[0] : null;
        var correlation = execution.Id.ToString(); var key = "workflow-execution:" + correlation;
        var masked = WorkflowPayloadMask.Mask(payload) ?? "";
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Messages\" (\"Id\",\"Origin\",\"WorkflowExecutionId\",\"CorrelationId\",\"Source\",\"Target\",\"SourceFormat\",\"TargetFormat\",\"Status\",\"CreatedAt\",\"DurationMs\",\"Attempts\",\"Payload\",\"IdempotencyKey\",\"MappingId\",\"SendToErp\",\"AsyncProcessing\",\"DispatchGeneration\") VALUES ({execution.Id},'Workflow',{execution.Id},{correlation},{source},{target},{sourceFormat},'Workflow','Processing',{execution.StartedAt},0,1,{masked},{key},{mapping},FALSE,FALSE,0)", ct);
        await Event(db, execution.Id, "Processing", "Actual workflow execution started; this record does not dispatch messages.", ct);
        await tx.CommitAsync(ct);
    }

    public static async Task Complete(WorkflowDbContext db, WorkflowExecutionRecord execution, CancellationToken ct)
    {
        if (execution.Status is not ("Completed" or "Failed" or "Cancelled" or "TimedOut" or "Interrupted")) throw new ArgumentException("A terminal workflow outcome is required.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var running = await db.Database.SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM \"WorkflowExecutions\" WHERE \"Id\"={execution.Id} AND \"Status\"='Running' FOR UPDATE").ToListAsync(ct);
        if (running.Count == 0) { await db.Entry(execution).ReloadAsync(ct); return; }
        var active = await db.Database.SqlQuery<Guid>($"SELECT \"Id\" AS \"Value\" FROM \"Messages\" WHERE \"WorkflowExecutionId\"={execution.Id} AND \"Origin\"='Workflow' AND \"Status\"='Processing' FOR UPDATE").ToListAsync(ct);
        if (active.Count == 0) return; // Idempotent completion or interrupted run already fenced.
        await db.SaveChangesAsync(ct);
        var status = execution.Status == "Completed" ? "Successful" : "Failed";
        var output = WorkflowPayloadMask.Mask(execution.Output);
        var error = status == "Successful" ? null : "Workflow ended: " + execution.Status + ". Inspect workflow execution history.";
        var format = OutputFormat(output);
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Messages\" SET \"Status\"={status},\"Output\"={output},\"Error\"={error},\"TargetFormat\"={format},\"DurationMs\"={execution.DurationMs} WHERE \"Id\"={execution.Id}", ct);
        foreach (var node in JsonSerializer.Deserialize<List<WorkflowNodeResult>>(execution.ResultsJson, WorkflowTypes.Json) ?? [])
            await Event(db, execution.Id, node.Status, $"{node.Type} / {node.NodeId}: {node.Status}; attempts={node.Attempts}; durationMs={node.DurationMs}", ct);
        await Event(db, execution.Id, status, "Actual workflow outcome: " + execution.Status + ".", ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{execution.Actor},'WorkflowMessageRecorded',{execution.Id.ToString()})", ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{execution.Actor},'WorkflowRun',{execution.Id.ToString()})", ct);
        await tx.CommitAsync(ct);
    }

    public static async Task Recover(WorkflowDbContext db, CancellationToken ct = default)
    {
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-1);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stale = await db.Executions.FromSqlInterpolated($"SELECT * FROM \"WorkflowExecutions\" WHERE \"Status\"='Running' AND \"StartedAt\" < {cutoff} FOR UPDATE SKIP LOCKED").ToListAsync(ct);
        foreach (var execution in stale)
        {
            execution.Status = "Interrupted";
            var changed = await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"Messages\" SET \"Status\"='Failed',\"Error\"='Workflow was interrupted; inspect execution before rerunning.' WHERE \"Origin\"='Workflow' AND \"WorkflowExecutionId\"={execution.Id} AND \"Status\"='Processing'", ct);
            if (changed > 0) await Event(db, execution.Id, "Failed", "Interrupted workflow recovered without retrying external side effects.", ct);
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    private static Task<int> Event(WorkflowDbContext db, Guid id, string status, string detail, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"MessageEvents\" (\"MessageId\",\"At\",\"Status\",\"Detail\") VALUES ({id},{DateTimeOffset.UtcNow},{status},{detail})", ct);
    private static string OutputFormat(string? output)
    {
        if (output is null) return "Workflow";
        try { using var _ = JsonDocument.Parse(output); return "JSON"; } catch (JsonException) { return output.TrimStart().StartsWith('<') ? "XML" : "Text"; }
    }
}
