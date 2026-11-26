using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using IntegrationHub.Application;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.API.Modules;

public static class WorkflowModule
{
    private static readonly SemaphoreSlim ExecutionSlots = new(4, 4);
    // Scheduler shares the same execution cap and durable execution/audit records as manual runs.
    internal static async Task<WorkflowExecutionRecord?> ExecuteScheduled(Guid workflowId, WorkflowInput input, WorkflowDbContext db, WorkflowEngine engine, IWorkflowRuntime runtime, string actor, CancellationToken ct)
    {
        var definition = await db.Definitions.FindAsync([workflowId], ct) ?? throw new ArgumentException("Workflow version does not exist.");
        if (!await ExecutionSlots.WaitAsync(0, ct)) return null;
        try
        {
            var record = new WorkflowExecutionRecord { WorkflowId = workflowId, Actor = actor };
            db.Executions.Add(record); await db.SaveChangesAsync(ct); var timer = Stopwatch.StartNew();
            try
            {
                var result = await engine.Run(JsonSerializer.Deserialize<WorkflowGraph>(definition.GraphJson, WorkflowTypes.Json)!, new(input.Payload, input.SourceFormat), runtime, record.Id.ToString(), ct);
                record.Status = result.Status; record.Output = WorkflowPayloadMask.Mask(result.Output); record.ResultsJson = JsonSerializer.Serialize(result.Results, WorkflowTypes.Json);
            }
            catch (OperationCanceledException) { record.Status = "Cancelled"; }
            catch (ArgumentException) { record.Status = "Failed"; }
            finally
            {
                record.DurationMs = timer.ElapsedMilliseconds; using var persist = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await using var tx = await db.Database.BeginTransactionAsync(persist.Token);
                await db.SaveChangesAsync(persist.Token); await Audit(db, actor, "WorkflowRun", record.Id, persist.Token); await tx.CommitAsync(persist.Token);
            }
            return record;
        }
        finally { ExecutionSlots.Release(); }
    }
    public static IServiceCollection AddWorkflowModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WorkflowDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Database"), p => p.MigrationsHistoryTable("__WorkflowMigrationsHistory")));
        services.AddSingleton<WorkflowEngine>();
        services.AddScoped<IWorkflowRuntime, ConfiguredWorkflowRuntime>();
        services.AddHttpClient("workflow-local", client => client.Timeout = TimeSpan.FromSeconds(5)).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        return services;
    }
    public static async Task InitializeWorkflowModule(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkflowDbContext>();
        await db.Database.MigrateAsync();
        await RecoverStaleExecutions(db);
    }
    public static void MapWorkflowEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/workflows").RequireAuthorization().RequireRateLimiting("api");
        group.MapGet("", async (WorkflowDbContext db) => (await db.Definitions.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(25).ToListAsync()).Select(View));
        group.MapGet("/types", () => WorkflowTypes.All);
        group.MapGet("/{id:guid}", async (Guid id, WorkflowDbContext db) => await db.Definitions.FindAsync(id) is { } definition ? Results.Ok(View(definition)) : Results.NotFound());
        group.MapPost("/validate", async (WorkflowGraph graph, IWorkflowRuntime runtime, CancellationToken ct) => Results.Ok(await Validate(graph, runtime, ct))).RequireAuthorization("Write");
        group.MapPost("", async (WorkflowGraph graph, WorkflowDbContext db, IWorkflowRuntime runtime, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct) =>
        {
            var validation = await Validate(graph, runtime, ct);
            if (!validation.Valid) return Results.BadRequest(validation);
            var json = JsonSerializer.Serialize(graph, WorkflowTypes.Json);
            if (json.Length > 64_000) return Results.BadRequest(new { error = "Workflow definition maximum 64000 characters." });
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({graph.Name},0))", ct);
            var version = (await db.Definitions.Where(x => x.Name == graph.Name).MaxAsync(x => (int?)x.Version, ct) ?? 0) + 1;
            var record = new WorkflowDefinitionRecord { Name = graph.Name, Version = version, GraphJson = json };
            db.Definitions.Add(record); await db.SaveChangesAsync(ct);
            await Audit(db, actor.Identity?.Name ?? "", "WorkflowSave", record.Id, ct); await tx.CommitAsync(ct);
            return Results.Ok(View(record));
        }).RequireAuthorization("Write");
        group.MapGet("/{id:guid}/executions", async (Guid id, WorkflowDbContext db) =>
        {
            await RecoverStaleExecutions(db);
            return await db.Executions.AsNoTracking().Where(x => x.WorkflowId == id).OrderByDescending(x => x.StartedAt).Take(20).Select(x => new { x.Id, x.WorkflowId, x.Status, x.StartedAt, x.DurationMs }).ToListAsync();
        });
        group.MapPost("/{id:guid}/run", async (Guid id, WorkflowInput input, WorkflowDbContext db, WorkflowEngine engine, IWorkflowRuntime runtime, System.Security.Claims.ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (input.Payload is null || input.Payload.Contains('\0') || input.Payload.Length > TransformationEngine.MaxCharacters || !new[] { "XML", "JSON", "CSV", "EDIFACT", "X12" }.Contains(input.SourceFormat)) return Results.BadRequest(new { error = "Source format and bounded text payload required (no NUL characters)." });
            var definition = await db.Definitions.FindAsync([id], ct);
            if (definition is null) return Results.NotFound();
            if (!await ExecutionSlots.WaitAsync(0, ct)) return Results.StatusCode(429);
            try
            {
                var execution = new WorkflowExecutionRecord { WorkflowId = id, Actor = actor.Identity?.Name ?? "" };
                db.Executions.Add(execution); await db.SaveChangesAsync(ct);
                var timer = Stopwatch.StartNew();
                try
                {
                    var result = await engine.Run(JsonSerializer.Deserialize<WorkflowGraph>(definition.GraphJson, WorkflowTypes.Json)!, new(input.Payload, input.SourceFormat), runtime, execution.Id.ToString(), ct);
                    execution.Status = result.Status; execution.Output = WorkflowPayloadMask.Mask(result.Output); execution.ResultsJson = JsonSerializer.Serialize(result.Results, WorkflowTypes.Json);
                }
                catch (OperationCanceledException) { execution.Status = "Cancelled"; }
                catch (ArgumentException ex) { execution.Status = "Failed"; execution.ResultsJson = JsonSerializer.Serialize(new[] { new WorkflowNodeResult("execution", "Engine", "Failed", 0, 0, null, null, ex.Message) }, WorkflowTypes.Json); }
                finally
                {
                    execution.DurationMs = timer.ElapsedMilliseconds;
                    using var persistBudget = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await using var completion = await db.Database.BeginTransactionAsync(persistBudget.Token);
                    await db.SaveChangesAsync(persistBudget.Token); await Audit(db, execution.Actor, "WorkflowRun", execution.Id, persistBudget.Token); await completion.CommitAsync(persistBudget.Token);
                }
                return Results.Ok(Execution(execution));
            }
            finally { ExecutionSlots.Release(); }
        }).RequireAuthorization("Operate");
        app.MapGet("/api/workflow-executions/{id:guid}", async (Guid id, WorkflowDbContext db) =>
        {
            await RecoverStaleExecutions(db);
            return await db.Executions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id) is { } execution ? Results.Ok(Execution(execution)) : Results.NotFound();
        }).RequireAuthorization("Operate").RequireRateLimiting("api");
    }
    private static async Task<WorkflowValidation> Validate(WorkflowGraph graph, IWorkflowRuntime runtime, CancellationToken ct)
    {
        var result = WorkflowValidator.Validate(graph);
        if (!result.Valid) return result;
        if (JsonSerializer.Serialize(graph, WorkflowTypes.Json).Length > 64_000) result.Errors.Add(new(null, "size", "Workflow definition maximum 64000 characters."));
        foreach (var node in graph.Nodes.Where(x => x.Type == "Mapping"))
            try { await runtime.GetMapping(Guid.Parse(node.Option("mappingId")), ct); }
            catch (ArgumentException ex) { result.Errors.Add(new(node.Id, "mapping", ex.Message)); }
        foreach (var node in graph.Nodes.Where(x => x.Type == "Validate" && x.Option("schemaId").Length > 0))
            try { await runtime.GetSchema(Guid.Parse(node.Option("schemaId")), ct); }
            catch (ArgumentException ex) { result.Errors.Add(new(node.Id, "schema", ex.Message)); }
        return new(result.Errors.Count == 0, result.Errors);
    }
    private static object View(WorkflowDefinitionRecord x) => new { x.Id, x.Name, x.Version, x.CreatedAt, Graph = JsonSerializer.Deserialize<WorkflowGraph>(x.GraphJson, WorkflowTypes.Json) };
    private static object Execution(WorkflowExecutionRecord x) => new { x.Id, x.WorkflowId, x.Status, x.StartedAt, x.DurationMs, x.Output, Results = JsonSerializer.Deserialize<List<WorkflowNodeResult>>(x.ResultsJson, WorkflowTypes.Json) };
    private static Task<int> Audit(WorkflowDbContext db, string actor, string action, Guid id, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{actor},{action},{id.ToString()})", ct);
    private static Task<int> RecoverStaleExecutions(WorkflowDbContext db)
    {
        // Runs have a 20-second execution plus 5-second persistence budget. Do not interrupt
        // another API instance's live run just because this instance starts or reads history.
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-1);
        return db.Executions.Where(x => x.Status == "Running" && x.StartedAt < cutoff).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Interrupted"));
    }
    public sealed record WorkflowInput(string Payload, string SourceFormat);
}

internal sealed class ConfiguredWorkflowRuntime(HubDbContext hub, IHttpClientFactory clients, IConfiguration configuration, IntegrationHub.Application.Protocols.IProtocolService protocols, IntegrationHub.Infrastructure.Operations.OperationsDbContext operations) : IWorkflowRuntime
{
    public async Task<(string Kind, string Definition)> GetSchema(Guid id, CancellationToken ct)
    {
        var schema = await operations.Schemas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ArgumentException("Selected schema version does not exist.");
        return (schema.Kind, schema.Definition);
    }
    public async Task<WorkflowValue> ExecuteConnector(string connection, IntegrationHub.Application.Protocols.ConnectorRequest request, CancellationToken ct)
    {
        try
        {
            var result = await protocols.Execute(connection, request, ct);
            if (result.StatusCode >= 400 || result.Fault is not null) throw new HttpRequestException("Configured protocol operation failed.");
            return new(result.Body, result.Format);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new HttpRequestException("Configured protocol timeout."); }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or Renci.SshNet.Common.SshConnectionException or Renci.SshNet.Common.SshOperationTimeoutException) { throw new HttpRequestException("Configured protocol transport failed."); }
    }
    public async Task<IReadOnlyList<MappingRule>> GetMapping(Guid id, CancellationToken ct)
    {
        var record = await hub.Mappings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new ArgumentException("Selected mapping does not exist.");
        return JsonSerializer.Deserialize<List<MappingRule>>(record.RulesJson) ?? [];
    }
    public async Task<string> Send(string connection, string method, string body, string idempotencyKey, CancellationToken ct)
    {
        var orders = new Uri(configuration["ERP:Url"] ?? "http://erp-mock:8080/orders");
        if (orders.Scheme != "http" || orders.UserInfo.Length > 0 || orders.Host is not ("erp-mock" or "localhost" or "127.0.0.1") || orders.AbsolutePath != "/orders") throw new ArgumentException("Workflow destination must be the configured local ERP mock profile.");
        var uri = connection switch { "local-erp-orders" => orders, "local-erp-health" => new Uri(orders.GetLeftPart(UriPartial.Authority) + "/health"), _ => throw new ArgumentException("Unknown local connection profile.") };
        if (method is not ("GET" or "POST")) throw new ArgumentException("Unsupported HTTP method.");
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (method == "POST") request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        try
        {
            using var response = await clients.CreateClient("workflow-local").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > 2_000_000) throw new ArgumentException("HTTP response exceeds 2 MB.");
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream(); var chunk = new byte[8192]; int read;
            while ((read = await stream.ReadAsync(chunk, ct)) > 0) { if (buffer.Length + read > 2_000_000) throw new ArgumentException("HTTP response exceeds 2 MB."); await buffer.WriteAsync(chunk.AsMemory(0, read), ct); }
            return Encoding.UTF8.GetString(buffer.ToArray());
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new HttpRequestException("Local endpoint timeout."); }
    }
}
