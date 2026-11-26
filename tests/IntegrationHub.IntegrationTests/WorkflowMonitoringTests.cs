using System.Net;
using System.Text.Json;
using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Operations;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public class WorkflowMonitoringTests
{
    [Fact]
    public async Task ActualCompletedRunHasOneDurableIdentityAndCannotEnterLegacyDispatch()
    {
        await using var f = await Fixture.Create();
        var mapping = new Mapping { Name = "synthetic-frozen", RulesJson = "[]" }; f.Hub.Mappings.Add(mapping); await f.Hub.SaveChangesAsync();
        var graph = Graph(mapping.Id); var run = await f.Begin(graph);
        var message = await f.Hub.Messages.AsNoTracking().SingleAsync();
        Assert.Equal(run.Id, message.Id); Assert.Equal(run.Id, message.WorkflowExecutionId); Assert.Equal("Workflow", message.Origin);
        Assert.Equal(run.Id.ToString(), message.CorrelationId); Assert.Equal(mapping.Id, message.MappingId); Assert.Equal("Processing", message.Status);
        Assert.False(message.SendToErp); Assert.False(message.AsyncProcessing); Assert.Empty(await f.Hub.Outbox.ToListAsync());
        Assert.DoesNotContain("synthetic-secret", message.Payload);
        run.Status = "Completed"; run.Output = "{\"orderNumber\":\"SYN-42\"}"; run.DurationMs = 42;
        run.ResultsJson = JsonSerializer.Serialize(new[] { new WorkflowNodeResult("send", "Send", "Completed", 1, 12, null, null, null) }, WorkflowTypes.Json);
        await WorkflowMonitorStore.Complete(f.Workflow, run, default);
        await WorkflowMonitorStore.Complete(f.Workflow, run, default);
        message = await f.Hub.Messages.AsNoTracking().Include(x => x.History).SingleAsync();
        Assert.Equal("Successful", message.Status); Assert.Equal("JSON", message.TargetFormat); Assert.Equal(run.Output, message.Output); Assert.Equal(42, message.DurationMs);
        Assert.Equal(3, message.History.Count); Assert.Single(message.History, x => x.Detail.Contains("Send / send"));
        Assert.Single(await f.Hub.Audit.Where(x => x.Action == "WorkflowMessageRecorded").ToListAsync());
        Assert.Single(await f.Hub.Audit.Where(x => x.Action == "WorkflowRun").ToListAsync());
        var handler = new NoDelivery(); using var http = new HttpClient(handler);
        // Even forged in-memory legacy fields cannot override the database origin guard.
        message.Status = "Failed"; message.AsyncProcessing = true; message.SendToErp = true;
        await new MessageProcessor(f.Hub, new TransformationEngine(), http, "http://localhost/orders").Process(message, dispatch: new(run.Id, 0, 2));
        Assert.Equal(0, handler.Calls); Assert.Equal("Successful", message.Status); Assert.Equal(1, message.Attempts);
        Assert.Throws<ArgumentException>(() => MessagingDispatch.Enqueue(f.Hub, message));
        Assert.False(await MessagingDispatch.Reprocess(f.Hub, run.Id, "{}", "synthetic", default));
        Assert.Empty(await f.Hub.Outbox.ToListAsync());
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("Cancelled")]
    [InlineData("TimedOut")]
    [InlineData("Interrupted")]
    public async Task NonSuccessfulTerminalStatesNeverBecomeSuccessful(string state)
    {
        await using var f = await Fixture.Create(); var run = await f.Begin(Graph());
        await Assert.ThrowsAsync<ArgumentException>(() => WorkflowMonitorStore.Complete(f.Workflow, run, default));
        run.Status = state; await WorkflowMonitorStore.Complete(f.Workflow, run, default);
        var message = await f.Hub.Messages.AsNoTracking().SingleAsync();
        Assert.Equal("Failed", message.Status); Assert.Contains(state, message.Error); Assert.Empty(await f.Hub.Outbox.ToListAsync());
    }

    [Fact]
    public async Task StaleRecoveryFencesLateSuccessWithoutInterruptingFreshExecution()
    {
        await using var f = await Fixture.Create(); var stale = await f.Begin(Graph(), DateTimeOffset.UtcNow.AddMinutes(-2)); var fresh = await f.Begin(Graph());
        await using (var recovery = f.NewWorkflow()) await WorkflowMonitorStore.Recover(recovery);
        stale.Status = "Completed"; stale.Output = "{\"late\":true}";
        await WorkflowMonitorStore.Complete(f.Workflow, stale, default);
        Assert.Equal("Interrupted", stale.Status);
        var old = await f.Hub.Messages.AsNoTracking().SingleAsync(x => x.Id == stale.Id); Assert.Equal("Failed", old.Status); Assert.Null(old.Output);
        Assert.Equal("Processing", (await f.Hub.Messages.AsNoTracking().SingleAsync(x => x.Id == fresh.Id)).Status);
        Assert.Empty(await f.Hub.Audit.Where(x => x.Action == "WorkflowMessageRecorded").ToListAsync()); Assert.Empty(await f.Hub.Outbox.ToListAsync());
    }

    [Fact]
    public async Task AdditiveUpgradePreservesLegacyContentIdentityAndDefaults()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build(); await postgres.StartAsync();
        await using var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(postgres.GetConnectionString()).Options);
        var previous = hub.Database.GetMigrations().Where(x => !x.EndsWith("WorkflowMonitoring")).Last();
        // Existing IDs predate this phase and use a short timestamp; use EF's own name resolver.
        await hub.GetService<IMigrator>().MigrateAsync(hub.GetService<IMigrationsIdGenerator>().GetName(previous));
        var id = Guid.NewGuid();
        await hub.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Messages\" (\"Id\",\"CorrelationId\",\"Source\",\"Target\",\"SourceFormat\",\"TargetFormat\",\"Status\",\"CreatedAt\",\"DurationMs\",\"Attempts\",\"Payload\",\"IdempotencyKey\",\"SendToErp\",\"AsyncProcessing\",\"DispatchGeneration\") VALUES ({id},'synthetic','legacy','local','JSON','JSON','Successful',now(),5,1,'synthetic-preserved','synthetic-key',FALSE,FALSE,0)");
        await hub.Database.MigrateAsync(); var legacy = await hub.Messages.AsNoTracking().SingleAsync();
        Assert.Equal(id, legacy.Id); Assert.Equal("synthetic-preserved", legacy.Payload); Assert.Equal("synthetic-key", legacy.IdempotencyKey); Assert.Equal("Message", legacy.Origin); Assert.Null(legacy.WorkflowExecutionId);
    }

    private static WorkflowGraph Graph(Guid? mapping = null) => new("Synthetic monitor QA", [new("start", "Start"), .. mapping is { } id ? new[] { new WorkflowNode("map", "Mapping", Config: new() { ["mappingId"] = id.ToString() }) } : Array.Empty<WorkflowNode>(), new("send", "Send", Config: new() { ["connection"] = "local-erp-orders" }), new("end", "End")], []);
    private sealed class NoDelivery : HttpMessageHandler { public int Calls; protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) { Calls++; return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)); } }
    private sealed class Fixture : IAsyncDisposable
    {
        public required PostgreSqlContainer Postgres; public required HubDbContext Hub; public required WorkflowDbContext Workflow;
        public WorkflowDbContext NewWorkflow() => new(new DbContextOptionsBuilder<WorkflowDbContext>().UseNpgsql(Postgres.GetConnectionString(), x => x.MigrationsHistoryTable("__WorkflowMigrationsHistory")).Options);
        public static async Task<Fixture> Create()
        {
            var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build(); await postgres.StartAsync();
            var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(postgres.GetConnectionString()).Options); await hub.Database.MigrateAsync();
            var f = new Fixture { Postgres = postgres, Hub = hub, Workflow = null! }; f.Workflow = f.NewWorkflow(); await f.Workflow.Database.MigrateAsync();
            await using var ops = new OperationsDbContext(new DbContextOptionsBuilder<OperationsDbContext>().UseNpgsql(postgres.GetConnectionString(), x => x.MigrationsHistoryTable("__OperationsMigrationsHistory")).Options); await ops.Database.MigrateAsync(); return f;
        }
        public async Task<WorkflowExecutionRecord> Begin(WorkflowGraph graph, DateTimeOffset? at = null)
        {
            var definition = new WorkflowDefinitionRecord { Name = graph.Name, GraphJson = "{}", Version = await Workflow.Definitions.CountAsync() + 1 }; Workflow.Definitions.Add(definition); await Workflow.SaveChangesAsync();
            var run = new WorkflowExecutionRecord { WorkflowId = definition.Id, Actor = "synthetic-reviewer", StartedAt = at ?? DateTimeOffset.UtcNow };
            await WorkflowMonitorStore.Begin(Workflow, run, graph, "{\"password\":\"synthetic-secret\",\"order\":42}", "JSON", default); return run;
        }
        public async ValueTask DisposeAsync() { await Workflow.DisposeAsync(); await Hub.DisposeAsync(); await Postgres.DisposeAsync(); }
    }
}
