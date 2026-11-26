using System.Security.Claims;
using IntegrationHub.Application.Operations;
using IntegrationHub.Infrastructure.Operations;

namespace IntegrationHub.API.Modules;

public static class RetentionEndpoints
{
    public static IServiceCollection AddRetentionExecution(this IServiceCollection services)
    { services.AddSingleton<RetentionPlanSigner>(); services.AddScoped<RetentionService>(); return services; }
    public static void MapRetentionExecution(this WebApplication app)
    {
        var group = app.MapGroup("/api/operations/retention").RequireAuthorization("Admin").RequireRateLimiting("api");
        group.MapGet("/capabilities", (IConfiguration configuration) => new { mode = "ManualContentErasure", executionEnabled = configuration.GetValue<bool>("Retention:ExecutionEnabled"), maxBatchSize = 50, confirmation = RetentionService.Confirmation, preserves = new[] { "message identity/idempotency", "audit", "definitions", "incomplete and failed messages; terminal workflow content is eligible" } });
        group.MapPost("/preview", async (PreviewRequest request, RetentionService retention, ClaimsPrincipal actor, CancellationToken ct) => Results.Ok(await retention.Preview(actor.Identity?.Name ?? "", request.BatchLimit, ct)));
        group.MapPost("/execute", async (ExecutionRequest request, RetentionService retention, IConfiguration configuration, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            try { return Results.Ok(await retention.Execute(actor.Identity?.Name ?? "", request.ApprovalToken, request.Confirmation, configuration.GetValue<bool>("Retention:ExecutionEnabled"), ct)); }
            catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
        });
    }
    public sealed record PreviewRequest(int BatchLimit = 20);
    public sealed record ExecutionRequest(string ApprovalToken, string Confirmation);
}
