using IntegrationHub.Application.Operations;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Operations;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public class RetentionTests
{
    [Fact]
    public async Task IsolatedApprovedContentErasurePreservesIdentityAuditAndActiveWork()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build(); await postgres.StartAsync(); var connection = postgres.GetConnectionString();
        await using var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(connection).Options); await hub.Database.MigrateAsync();
        await using var workflows = new WorkflowDbContext(new DbContextOptionsBuilder<WorkflowDbContext>().UseNpgsql(connection, o => o.MigrationsHistoryTable("__WorkflowMigrationsHistory")).Options); await workflows.Database.MigrateAsync();
        await using var operations = new OperationsDbContext(new DbContextOptionsBuilder<OperationsDbContext>().UseNpgsql(connection, o => o.MigrationsHistoryTable("__OperationsMigrationsHistory")).Options); await operations.Database.MigrateAsync();
        var old = new Message { Status = "Successful", Payload = "synthetic-old-content", Output = "synthetic-output", IdempotencyKey = "synthetic-retained-key", CreatedAt = DateTimeOffset.UtcNow.AddDays(-90) }; old.History.Add(new() { Status = "Successful", Detail = "synthetic-sensitive-history" });
        var failed = new Message { Status = "Failed", Payload = "protected-failure", IdempotencyKey = "failed", CreatedAt = old.CreatedAt };
        var pending = new Message { Status = "Pending", Payload = "protected-pending", IdempotencyKey = "pending", CreatedAt = old.CreatedAt };
        var fresh = new Message { Status = "Successful", Payload = "protected-fresh", IdempotencyKey = "fresh" };
        var withOutbox = new Message { Status = "Successful", Payload = "protected-outbox", IdempotencyKey = "outbox", CreatedAt = old.CreatedAt };
        hub.Messages.AddRange(old, failed, pending, fresh, withOutbox); MessagingDispatch.Enqueue(hub, withOutbox); await hub.SaveChangesAsync();
        var definition = new WorkflowDefinitionRecord { Name = "retention-isolated", Version = 1, GraphJson = "{}" }; workflows.Definitions.Add(definition); await workflows.SaveChangesAsync();
        var execution = new WorkflowExecutionRecord { WorkflowId = definition.Id, Status = "Completed", StartedAt = old.CreatedAt, Output = "synthetic-history", ResultsJson = "[{\"synthetic\":true}]" }; workflows.Executions.Add(execution); await workflows.SaveChangesAsync();
        using var signer = new RetentionPlanSigner(); var service = new RetentionService(hub, signer);
        var preview = await service.Preview("synthetic-admin", 2, default); Assert.Equal(2, preview.Candidates.Count); Assert.True(preview.DryRun);
        Assert.Equal("synthetic-old-content", (await hub.Messages.AsNoTracking().SingleAsync(x => x.Id == old.Id)).Payload);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Execute("synthetic-admin", preview.ApprovalToken, RetentionService.Confirmation, false, default));
        await Assert.ThrowsAsync<ArgumentException>(() => service.Execute("synthetic-admin", preview.ApprovalToken, "wrong confirmation", true, default));
        hub.ChangeTracker.Clear(); var result = await service.Execute("synthetic-admin", preview.ApprovalToken, RetentionService.Confirmation, true, default);
        Assert.Equal(1, result.MessagesErased); Assert.Equal(1, result.ExecutionsErased); Assert.Equal(1, result.HistoryRowsDeleted);
        var retained = await hub.Messages.AsNoTracking().SingleAsync(x => x.Id == old.Id); Assert.Equal(RetentionService.ErasedPayload, retained.Payload); Assert.Equal("synthetic-retained-key", retained.IdempotencyKey); Assert.Equal("Successful", retained.Status); Assert.Null(retained.Output);
        Assert.Equal(5, await hub.Messages.CountAsync()); Assert.Equal(4, await hub.Messages.CountAsync(x => x.Id != old.Id && x.Payload.StartsWith("protected-")));
        await workflows.Entry(execution).ReloadAsync(); Assert.Null(execution.Output); Assert.Equal("[]", execution.ResultsJson);
        Assert.True(await hub.Audit.AnyAsync(x => x.Action == "RetentionApplied" && x.Resource == preview.PlanId.ToString()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Execute("synthetic-admin", preview.ApprovalToken, RetentionService.Confirmation, true, default));
        var empty = await service.Preview("synthetic-admin", 50, default); Assert.Empty(empty.Candidates);
    }
    [Fact]
    public async Task PolicyChangeAndBatchBoundsPreventUnreviewedErasure()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build(); await postgres.StartAsync(); var connection = postgres.GetConnectionString();
        await using var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(connection).Options); await hub.Database.MigrateAsync();
        await using var wf = new WorkflowDbContext(new DbContextOptionsBuilder<WorkflowDbContext>().UseNpgsql(connection, o => o.MigrationsHistoryTable("__WorkflowMigrationsHistory")).Options); await wf.Database.MigrateAsync();
        await using var ops = new OperationsDbContext(new DbContextOptionsBuilder<OperationsDbContext>().UseNpgsql(connection, o => o.MigrationsHistoryTable("__OperationsMigrationsHistory")).Options); await ops.Database.MigrateAsync();
        for (var i = 0; i < 3; i++) hub.Messages.Add(new() { Status = "Successful", Payload = "synthetic-" + i, IdempotencyKey = "key-" + i, CreatedAt = DateTimeOffset.UtcNow.AddDays(-90) }); await hub.SaveChangesAsync();
        using var signer = new RetentionPlanSigner(); var service = new RetentionService(hub, signer);
        await Assert.ThrowsAsync<ArgumentException>(() => service.Preview("synthetic-admin", 51, default));
        var plan = await service.Preview("synthetic-admin", 1, default); Assert.Single(plan.Candidates);
        await ops.Retention.ExecuteUpdateAsync(s => s.SetProperty(x => x.RetentionDays, 60));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Execute("synthetic-admin", plan.ApprovalToken, RetentionService.Confirmation, true, default));
        Assert.Equal(3, await hub.Messages.CountAsync(x => x.Payload.StartsWith("synthetic-")));
    }
}
