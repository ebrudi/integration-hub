using System.Diagnostics;
using System.Net.Mail;
using System.Security.Claims;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IntegrationHub.API.Modules;

public static class PartnerEndpoints
{
    public static async Task<string?> ValidatePartner(Partner value, HubDbContext db, WorkflowDbContext workflows, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(value.Code) || value.Code.Length > 50 || value.Code.Any(char.IsControl) || string.IsNullOrWhiteSpace(value.Name) || value.Name.Length > 100 || value.Name.Any(char.IsControl) || value.Email is null || value.Email.Length > 200 || value.Email.Length > 0 && !MailAddress.TryCreate(value.Email, out _)) return "Valid bounded partner code, name and contact email required.";
        if (value.MessageTypes is null || value.MessageTypes.Length > 100 || value.MessageTypes.Split(',', StringSplitOptions.TrimEntries).Any(x => !new[] { "XML", "JSON", "CSV", "EDIFACT", "X12" }.Contains(x))) return "Supported formats: XML, JSON, CSV, EDIFACT, X12. EDI profile scope remains separately documented.";
        if (!new[] { "local-erp-orders", "local-erp-health" }.Contains(value.ConnectionProfile)) return "Select an existing local connection profile.";
        if (value.MappingId.HasValue && !await db.Mappings.AnyAsync(x => x.Id == value.MappingId, ct)) return "Selected mapping version does not exist.";
        if (value.WorkflowId.HasValue && !await workflows.Definitions.AnyAsync(x => x.Id == value.WorkflowId, ct)) return "Selected workflow version does not exist.";
        return null;
    }
    public static void MapPartnerExtensions(this WebApplication app)
    {
        var group = app.MapGroup("/api/partners").RequireAuthorization().RequireRateLimiting("api");
        group.MapPost("/{id:guid}/update", async (Guid id, PartnerUpdate request, HubDbContext db, WorkflowDbContext workflows, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (!request.IsActive.HasValue) return Results.BadRequest(new { error = "Explicit isActive value required." });
            var existing = await db.Partners.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (existing is null) return Results.NotFound();
            var candidate = new Partner { Code = request.Code, Name = request.Name, Email = request.Email, IsActive = request.IsActive.Value, MessageTypes = request.MessageTypes, MappingId = request.MappingId, WorkflowId = request.WorkflowId, ConnectionProfile = request.ConnectionProfile };
            if (await ValidatePartner(candidate, db, workflows, ct) is { } error) return Results.BadRequest(new { error });
            if (existing.Code != candidate.Code && await db.Messages.AnyAsync(x => x.Source == existing.Code || x.Target == existing.Code, ct)) return Results.Conflict(new { error = "A partner code with message history is immutable; edit its name/contact instead." });
            existing.Code = candidate.Code; existing.Name = candidate.Name; existing.Email = candidate.Email; existing.IsActive = candidate.IsActive; existing.MessageTypes = candidate.MessageTypes; existing.MappingId = candidate.MappingId; existing.WorkflowId = candidate.WorkflowId; existing.ConnectionProfile = candidate.ConnectionProfile;
            db.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "PartnerUpdate", Resource = id.ToString() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(new { error = "Partner code already exists." }); }
            return Results.Ok(existing);
        }).RequireAuthorization("Write");
        group.MapGet("/{id:guid}/details", async (Guid id, HubDbContext db, WorkflowDbContext workflows, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            var partner = await db.Partners.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (partner is null) return Results.NotFound();
            var messages = db.Messages.AsNoTracking().Where(x => x.Source == partner.Code || x.Target == partner.Code);
            var total = await messages.CountAsync(ct); var successful = await messages.CountAsync(x => x.Status == "Successful", ct); var failed = await messages.CountAsync(x => x.Status == "Failed" || x.Status == "DeadLettered", ct);
            return Results.Ok(new
            {
                partner,
                mapping = partner.MappingId.HasValue ? await db.Mappings.Where(x => x.Id == partner.MappingId).Select(x => new { x.Id, x.Name, x.Version }).SingleOrDefaultAsync(ct) : null,
                workflow = partner.WorkflowId.HasValue ? await workflows.Definitions.Where(x => x.Id == partner.WorkflowId).Select(x => new { x.Id, x.Name, x.Version }).SingleOrDefaultAsync(ct) : null,
                stats = new { total, successful, failed, pending = total - successful - failed, successRate = total == 0 ? 0 : Math.Round(100d * successful / total, 1), averageDurationMs = await messages.Select(x => (double?)x.DurationMs).AverageAsync(ct) ?? 0 },
                history = await messages.OrderByDescending(x => x.CreatedAt).Take(20).Select(MessageViews.Summary).ToListAsync(ct)
            });
        });
        var connections = app.MapGroup("/api/connections").RequireAuthorization().RequireRateLimiting("api");
        connections.MapGet("", () => new[]
        {
            new { id = "local-erp-orders", name = "Synthetic ERP orders", protocol = "REST / Webhook", method = "POST", destination = "Server-configured local ERP /orders", credentials = "None (isolated synthetic mock)", managedBy = "Deployment configuration", editable = false },
            new { id = "local-erp-health", name = "Synthetic ERP health", protocol = "HTTP", method = "GET", destination = "Server-configured local ERP /health", credentials = "None (isolated synthetic mock)", managedBy = "Deployment configuration", editable = false }
        });
        connections.MapPost("/{id}/test", async (string id, IWorkflowRuntime runtime, CancellationToken ct) =>
        {
            if (!new[] { "local-erp-orders", "local-erp-health" }.Contains(id)) return Results.BadRequest(new { error = "Unknown configured local profile." });
            var watch = Stopwatch.StartNew();
            try { await runtime.Send(id, "GET", "{}", Guid.NewGuid().ToString(), ct); return Results.Ok(new { profileId = id, success = true, durationMs = watch.ElapsedMilliseconds, message = "Configured local endpoint returned a successful HTTP response." }); }
            catch (HttpRequestException) { return Results.Ok(new { profileId = id, success = false, durationMs = watch.ElapsedMilliseconds, message = "Local mock connection failed." }); }
        }).RequireAuthorization("Write");
    }
    public sealed record PartnerUpdate(string Code, string Name, string Email, bool? IsActive, string MessageTypes, Guid? MappingId = null, Guid? WorkflowId = null, string ConnectionProfile = "local-erp-orders");
}
