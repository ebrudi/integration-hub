using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public sealed class WorkflowPersistenceTests
{
    [Fact]
    public async Task SeparateMigrationHistoriesPreserveHubDataAndEnforceWorkflowConstraints()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build();
        await postgres.StartAsync();
        var connection = postgres.GetConnectionString();
        var hubOptions = new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(connection).Options;
        var workflowOptions = new DbContextOptionsBuilder<WorkflowDbContext>().UseNpgsql(connection,
            o => o.MigrationsHistoryTable("__WorkflowMigrationsHistory")).Options;
        var messageId = Guid.NewGuid();
        await using (var hub = new HubDbContext(hubOptions))
        {
            await hub.Database.MigrateAsync();
            hub.Messages.Add(new() { Id = messageId, IdempotencyKey = "workflow-coexistence", Payload = "synthetic-preserved" });
            await hub.SaveChangesAsync();
        }
        Guid definitionId;
        Guid executionId;
        const string graph = "{\"nodes\":[{\"id\":\"start\",\"type\":\"start\"}]}";
        const string history = "[{\"nodeId\":\"start\",\"status\":\"Successful\"}]";
        await using (var workflows = new WorkflowDbContext(workflowOptions))
        {
            Assert.False(workflows.Database.HasPendingModelChanges());
            await workflows.Database.MigrateAsync();
            Assert.Equal(new[] { "202611260101_InitialWorkflow" }, await workflows.Database.GetAppliedMigrationsAsync());
            var definition = new WorkflowDefinitionRecord { Name = "Synthetic workflow", Version = 1, GraphJson = graph };
            workflows.Definitions.Add(definition);
            await workflows.SaveChangesAsync();
            definitionId = definition.Id;
            var execution = new WorkflowExecutionRecord { WorkflowId = definition.Id, Actor = "synthetic-operator", Status = "Successful", ResultsJson = history, Output = "synthetic-output", DurationMs = 15 };
            workflows.Executions.Add(execution);
            await workflows.SaveChangesAsync();
            executionId = execution.Id;
            workflows.Definitions.Add(new() { Name = definition.Name, Version = 1, GraphJson = graph });
            await Assert.ThrowsAsync<DbUpdateException>(() => workflows.SaveChangesAsync());
            workflows.ChangeTracker.Clear();
            workflows.Definitions.Add(new() { Name = definition.Name, Version = 2, GraphJson = graph });
            await workflows.SaveChangesAsync();
            workflows.Executions.Add(new() { WorkflowId = Guid.NewGuid(), Actor = "synthetic", ResultsJson = "[]" });
            await Assert.ThrowsAsync<DbUpdateException>(() => workflows.SaveChangesAsync());
            workflows.ChangeTracker.Clear();
            workflows.Definitions.Remove(await workflows.Definitions.SingleAsync(x => x.Id == definitionId));
            await Assert.ThrowsAsync<DbUpdateException>(() => workflows.SaveChangesAsync());
        }
        await using (var restored = new WorkflowDbContext(workflowOptions))
        {
            await restored.Database.MigrateAsync();
            Assert.False(restored.Database.HasPendingModelChanges());
            Assert.Equal(2, await restored.Definitions.CountAsync());
            Assert.Equal(graph, (await restored.Definitions.SingleAsync(x => x.Id == definitionId)).GraphJson);
            var execution = await restored.Executions.SingleAsync(x => x.Id == executionId);
            Assert.Equal(history, execution.ResultsJson);
            Assert.Equal("synthetic-output", execution.Output);
        }
        await using var preserved = new HubDbContext(hubOptions);
        await preserved.Database.MigrateAsync();
        Assert.False(preserved.Database.HasPendingModelChanges());
        var applied = (await preserved.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Equal(4, applied.Length);
        Assert.Contains("20261126205204_WorkflowMonitoring", applied);
        var message = await preserved.Messages.SingleAsync(x => x.Id == messageId);
        Assert.Equal("synthetic-preserved", message.Payload);
        Assert.Equal("Message", message.Origin);
        Assert.Null(message.WorkflowExecutionId);
    }
}
