using System.Diagnostics;
using System.Security.Claims;
using IntegrationHub.Application;
using IntegrationHub.Application.Operations;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Operations;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.API.Modules;

public static class OperationsModule
{
    public static IServiceCollection AddOperationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<OperationsDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Database"), p => p.MigrationsHistoryTable("__OperationsMigrationsHistory")));
        services.AddScoped<ScheduleDispatcher>(); services.AddHostedService<SchedulePump>(); return services;
    }
    public static async Task InitializeOperationsModule(this WebApplication app)
    {
        using var scope = app.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<OperationsDbContext>().Database.MigrateAsync();
    }
    public static void MapOperationsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/operations/retention", async (OperationsDbContext db, HubDbContext hub, WorkflowDbContext workflows) =>
        {
            var days = (await db.Retention.AsNoTracking().SingleAsync()).RetentionDays; var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
            return Results.Ok(new { retentionDays = days, mode = "PreviewOnly", eligibleMessages = await hub.Messages.CountAsync(x => x.CreatedAt < cutoff), eligibleWorkflowExecutions = await workflows.Executions.CountAsync(x => x.StartedAt < cutoff) });
        }).RequireAuthorization("Admin").RequireRateLimiting("api");
        app.MapPost("/api/operations/retention", async (RetentionRequest request, OperationsDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (request.RetentionDays is < 7 or > 3650) return Results.BadRequest(new { error = "Retention must be 7..3650 days; preview only, no deletion is performed." });
            await using var tx = await db.Database.BeginTransactionAsync(ct); var settings = await db.Retention.SingleAsync(ct); settings.RetentionDays = request.RetentionDays; await db.SaveChangesAsync(ct);
            await Audit(db, actor, "RetentionSettingsUpdate", Guid.Empty, ct); await tx.CommitAsync(ct); return Results.Ok(new { request.RetentionDays, mode = "PreviewOnly" });
        }).RequireAuthorization("Admin").RequireRateLimiting("api");
        app.MapPost("/api/operations/reprocess", async (BatchRequest request, HubDbContext hub, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (request.Ids is null || request.Ids.Length is < 1 or > 20 || request.Ids.Distinct().Count() != request.Ids.Length) return Results.BadRequest(new { error = "Choose 1..20 distinct message IDs." });
            var batchId = Guid.NewGuid(); hub.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "BatchReprocessStarted", Resource = $"{batchId}:{request.Ids.Length}" }); await hub.SaveChangesAsync(ct);
            var items = new List<object>();
            foreach (var id in request.Ids)
            {
                if (!await hub.Messages.AnyAsync(x => x.Id == id, ct)) { items.Add(new { id, status = "Missing" }); continue; }
                var queued = await MessagingDispatch.Reprocess(hub, id, null, actor.Identity?.Name ?? "", ct);
                items.Add(new { id, status = queued ? "Queued" : "Skipped" });
                hub.ChangeTracker.Clear();
            }
            hub.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "BatchReprocessCompleted", Resource = batchId.ToString() }); await hub.SaveChangesAsync(ct);
            return Results.Ok(new { batchId, items });
        }).RequireAuthorization("Operate").RequireRateLimiting("api");
        var schemas = app.MapGroup("/api/schemas").RequireAuthorization().RequireRateLimiting("api");
        schemas.MapGet("", async (OperationsDbContext db) => await db.Schemas.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync());
        schemas.MapGet("/{id:guid}", async (Guid id, OperationsDbContext db) => await db.Schemas.FindAsync(id) is { } record ? Results.Ok(record) : Results.NotFound());
        schemas.MapPost("/validate", (SchemaValidationRequest request) => Results.Ok(SchemaValidation.Validate(request.Kind, request.Definition, request.Payload))).RequireAuthorization("Operate");
        schemas.MapPost("", async (SchemaRequest request, OperationsDbContext db, HubDbContext hub, WorkflowDbContext workflows, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            Name(request.Name); SchemaValidation.Definition(request.Kind, request.Definition);
            if (request.MappingId is { } mapping && !await hub.Mappings.AnyAsync(x => x.Id == mapping, ct) || request.WorkflowId is { } workflow && !await workflows.Definitions.AnyAsync(x => x.Id == workflow, ct)) return Results.BadRequest(new { error = "Associated immutable mapping/workflow version does not exist." });
            await using var tx = await db.Database.BeginTransactionAsync(ct); await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"schema:" + request.Name},0))", ct);
            var version = (await db.Schemas.Where(x => x.Name == request.Name).MaxAsync(x => (int?)x.Version, ct) ?? 0) + 1;
            var record = new SchemaRecord { Name = request.Name, Kind = request.Kind, Version = version, Definition = request.Definition, MappingId = request.MappingId, WorkflowId = request.WorkflowId };
            db.Schemas.Add(record); await db.SaveChangesAsync(ct); await Audit(db, actor, "SchemaSave", record.Id, ct); await tx.CommitAsync(ct); return Results.Ok(record);
        }).RequireAuthorization("Write");
        var schedules = app.MapGroup("/api/schedules").RequireAuthorization().RequireRateLimiting("api");
        schedules.MapGet("", async (OperationsDbContext db) => (await db.Schedules.AsNoTracking().OrderBy(x => x.Name).Take(20).ToListAsync()).Select(ScheduleView));
        schedules.MapGet("/{id:guid}/runs", async (Guid id, OperationsDbContext db) => await db.Runs.AsNoTracking().Where(x => x.ScheduleId == id).OrderByDescending(x => x.StartedAt).Take(50).ToListAsync());
        schedules.MapPost("", async (ScheduleRequest request, OperationsDbContext db, WorkflowDbContext workflows, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            Name(request.Name);
            if (request.Expression is null || request.Timezone is null || request.Timezone.Length > 100 || request.Payload is null || request.Payload.Length > TransformationEngine.MaxCharacters || request.Payload.Contains('\0') || request.SourceFormat is not ("XML" or "JSON" or "CSV")) return Results.BadRequest(new { error = "Bounded schedule configuration and supported source format required." });
            var next = ScheduleClock.Next(request.Kind, request.Expression, request.Timezone, DateTimeOffset.UtcNow);
            if (!await workflows.Definitions.AnyAsync(x => x.Id == request.WorkflowId, ct)) return Results.BadRequest(new { error = "Workflow version does not exist." });
            await using var tx = await db.Database.BeginTransactionAsync(ct); await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(2026112603)", ct);
            if (await db.Schedules.CountAsync(ct) >= 20) return Results.Conflict(new { error = "Maximum 20 schedules in this local workspace." });
            var record = new ScheduleRecord { Name = request.Name, WorkflowId = request.WorkflowId, Kind = request.Kind, Expression = request.Expression, Timezone = request.Timezone, Payload = request.Payload, SourceFormat = request.SourceFormat, IsEnabled = request.IsEnabled, NextRunAt = next };
            db.Schedules.Add(record); await db.SaveChangesAsync(ct); await Audit(db, actor, "ScheduleCreate", record.Id, ct); await tx.CommitAsync(ct); return Results.Ok(ScheduleView(record));
        }).RequireAuthorization("Write");
        schedules.MapPost("/{id:guid}/toggle", async (Guid id, ToggleRequest request, OperationsDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var record = await db.Schedules.FromSqlInterpolated($"SELECT * FROM \"Schedules\" WHERE \"Id\"={id} FOR UPDATE").SingleOrDefaultAsync(ct); if (record is null) return Results.NotFound();
            record.IsEnabled = request.IsEnabled; if (record.IsEnabled) record.NextRunAt = ScheduleClock.Next(record.Kind, record.Expression, record.Timezone, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct); await Audit(db, actor, "ScheduleToggle", id, ct); await tx.CommitAsync(ct); return Results.Ok(ScheduleView(record));
        }).RequireAuthorization("Write");
        schedules.MapPost("/{id:guid}/trigger", async (Guid id, ScheduleDispatcher dispatcher, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            var run = await dispatcher.Dispatch(id, true, actor.Identity?.Name ?? "", ct); return run is null ? Results.Conflict(new { error = "Schedule missing or execution already leased." }) : Results.Ok(new { run.Status, run.ExecutionId, run.Id });
        }).RequireAuthorization("Operate");
    }
    private static void Name(string name) { if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || name.Any(char.IsControl)) throw new ArgumentException("Name must be 1..100 printable characters."); }
    private static object ScheduleView(ScheduleRecord r) => new { r.Id, r.Name, r.WorkflowId, r.Kind, r.Expression, r.Timezone, r.IsEnabled, r.NextRunAt, r.LastRunAt, r.LastStatus };
    private static Task<int> Audit(OperationsDbContext db, ClaimsPrincipal actor, string action, Guid id, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{actor.Identity!.Name ?? ""},{action},{id.ToString()})", ct);
    public sealed record SchemaRequest(string Name, string Kind, string Definition, Guid? MappingId = null, Guid? WorkflowId = null);
    public sealed record SchemaValidationRequest(string Kind, string Definition, string Payload);
    public sealed record ScheduleRequest(string Name, Guid WorkflowId, string Kind, string Expression, string Timezone, bool IsEnabled, string Payload, string SourceFormat);
    public sealed record ToggleRequest([property: System.Text.Json.Serialization.JsonRequired] bool IsEnabled);
    public sealed record BatchRequest(Guid[] Ids);
    public sealed record RetentionRequest(int RetentionDays);
}

public sealed class ScheduleDispatcher(OperationsDbContext db, WorkflowDbContext workflows, WorkflowEngine engine, IWorkflowRuntime runtime)
{
    public async Task<ScheduleRunRecord?> Dispatch(Guid id, bool manual, string actor, CancellationToken ct)
    {
        ScheduleRecord schedule; var now = DateTimeOffset.UtcNow;
        await using (var claim = await db.Database.BeginTransactionAsync(ct))
        {
            var found = await db.Schedules.FromSqlInterpolated($"SELECT * FROM \"Schedules\" WHERE \"Id\"={id} FOR UPDATE SKIP LOCKED").SingleOrDefaultAsync(ct);
            if (found is null || found.LeaseUntil > now || !manual && (!found.IsEnabled || found.NextRunAt > now)) return null;
            schedule = found;
            // A crashed run is retained as Interrupted; missed periods coalesce to one bounded run.
            await db.Runs.Where(x => x.ScheduleId == id && x.Status == "Running").ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Interrupted"), ct);
            schedule.LeaseUntil = DateTimeOffset.UtcNow.AddSeconds(90); schedule.LastRunAt = now; schedule.LastStatus = "Running";
            schedule.NextRunAt = ScheduleClock.Next(schedule.Kind, schedule.Expression, schedule.Timezone, now);
            await db.SaveChangesAsync(ct); await claim.CommitAsync(ct);
        }
        var run = new ScheduleRunRecord { ScheduleId = id }; db.Runs.Add(run); await db.SaveChangesAsync(ct); var timer = Stopwatch.StartNew();
        try
        {
            if (schedule.LeaseUntil < DateTimeOffset.UtcNow.AddSeconds(30)) throw new InvalidOperationException("Schedule lease no longer has an execution budget.");
            var execution = await WorkflowModule.ExecuteScheduled(schedule.WorkflowId, new(schedule.Payload, schedule.SourceFormat), workflows, engine, runtime, actor, ct);
            run.ExecutionId = execution?.Id; run.Status = execution?.Status ?? "Busy";
        }
        catch (OperationCanceledException) { run.Status = "Cancelled"; run.Error = "Execution cancelled."; }
        catch (Exception) { run.Status = "Failed"; run.Error = "Scheduled workflow failed; inspect execution history."; }
        finally
        {
            using var persist = new CancellationTokenSource(TimeSpan.FromSeconds(5)); await using var tx = await db.Database.BeginTransactionAsync(persist.Token);
            run.DurationMs = timer.ElapsedMilliseconds;
            await db.SaveChangesAsync(persist.Token);
            // Fence completion against a newer claim after a stalled database write/restart.
            await db.Schedules.Where(x => x.Id == id && x.LeaseUntil == schedule.LeaseUntil).ExecuteUpdateAsync(s => s.SetProperty(x => x.LastStatus, run.Status).SetProperty(x => x.LeaseUntil, (DateTimeOffset?)null), persist.Token);
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Audit\" (\"At\",\"Actor\",\"Action\",\"Resource\") VALUES ({DateTimeOffset.UtcNow},{actor},{"ScheduleRun"},{run.Id.ToString()})", persist.Token); await tx.CommitAsync(persist.Token);
        }
        return run;
    }
}
internal sealed class SchedulePump(IServiceScopeFactory scopes, ILogger<SchedulePump> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Application startup migrations must finish before the first poll.
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<OperationsDbContext>(); var now = DateTimeOffset.UtcNow;
                var due = await db.Schedules.AsNoTracking().Where(x => x.IsEnabled && x.NextRunAt <= now && (x.LeaseUntil == null || x.LeaseUntil <= now)).OrderBy(x => x.NextRunAt).Select(x => x.Id).Take(4).ToListAsync(stoppingToken);
                foreach (var id in due)
                {
                    using var runScope = scopes.CreateScope(); await runScope.ServiceProvider.GetRequiredService<ScheduleDispatcher>().Dispatch(id, false, "scheduler", stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception) { logger.LogWarning("Scheduler poll deferred after infrastructure failure."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
