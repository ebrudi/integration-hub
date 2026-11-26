using System.Security.Claims;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IntegrationHub.API.Modules;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/users").RequireAuthorization("Admin").RequireRateLimiting("api");
        users.MapGet("", async (HubDbContext db, CancellationToken ct) => Results.Ok(await db.Users.AsNoTracking().OrderBy(x => x.Username).Select(x => new UserView(x.Id, x.Username, x.Role, x.IsActive, x.IsDevelopmentDemo)).ToListAsync(ct)));
        users.MapPost("", async (CreateUserRequest req, HubDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (!UserSecurity.ValidUsername(req.Username) || !UserSecurity.ValidPassword(req.Password) || !UserSecurity.ValidRole(req.Role))
                return Results.BadRequest(new { error = "Username requires 3-100 ASCII letters, digits, dot, underscore or hyphen; password requires 16-256 characters; choose a supported role." });
            var user = new User { Username = req.Username, Role = req.Role, PasswordHash = Passwords.Hash(req.Password) };
            db.Users.Add(user);
            db.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "UserCreate", Resource = user.Id.ToString() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            { return Results.Conflict(new { error = "Username already exists." }); }
            return Results.Created($"/api/users/{user.Id}", View(user));
        });
        users.MapPost("/{id:guid}/update", async (Guid id, UpdateUserRequest req, HubDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (!UserSecurity.ValidRole(req.Role)) return Results.BadRequest(new { error = "Unsupported role." });
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Serialize administrator membership changes, including across multiple API instances.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(173529812, 1)", ct);
            var currentActor = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Username == actor.Identity!.Name, ct);
            if (currentActor?.Role != "Admin" || !UserSecurity.TokenCurrent(currentActor, actor, app.Environment.IsDevelopment())) return Results.Unauthorized();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\"={id} FOR UPDATE", ct);
            var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (user == null) return Results.NotFound();
            var removesAdmin = user.Role == "Admin" && user.IsActive && (req.Role != "Admin" || !req.IsActive);
            if (actor.Identity?.Name == user.Username && (req.Role != "Admin" || !req.IsActive))
                return Results.Conflict(new { error = "An administrator cannot deactivate or demote their own account." });
            var development = app.Environment.IsDevelopment();
            if (removesAdmin && !await db.Users.AnyAsync(x => x.Id != id && x.Role == "Admin" && x.IsActive && (development || !x.IsDevelopmentDemo), ct))
                return Results.Conflict(new { error = "At least one active administrator is required." });
            if (user.Role != req.Role || user.IsActive != req.IsActive)
            {
                var roleChanged = user.Role != req.Role;
                var activeChanged = user.IsActive != req.IsActive;
                user.Role = req.Role; user.IsActive = req.IsActive; user.SecurityVersion = checked(user.SecurityVersion + 1);
                if (roleChanged) db.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "UserRoleUpdate", Resource = id.ToString() });
                if (activeChanged) db.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "UserActiveUpdate", Resource = id.ToString() });
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return Results.Ok(View(user));
        });
        users.MapPost("/{id:guid}/password", async (Guid id, ResetPasswordRequest req, HubDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (!UserSecurity.ValidPassword(req.Password)) return Results.BadRequest(new { error = "Password requires 16-256 characters." });
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\"={id} FOR UPDATE", ct);
            var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (user == null) return Results.NotFound();
            user.PasswordHash = Passwords.Hash(req.Password); user.SecurityVersion = checked(user.SecurityVersion + 1);
            db.Audit.Add(new() { Actor = actor.Identity?.Name ?? "", Action = "UserPasswordReset", Resource = id.ToString() });
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            return Results.Ok(View(user));
        });
    }
    private static UserView View(User user) => new(user.Id, user.Username, user.Role, user.IsActive, user.IsDevelopmentDemo);
    public sealed record UserView(Guid Id, string Username, string Role, bool IsActive, bool IsDevelopmentDemo);
    public sealed record CreateUserRequest(string Username, string Password, string Role);
    public sealed record UpdateUserRequest(string Role, [property: System.Text.Json.Serialization.JsonRequired] bool IsActive);
    public sealed record ResetPasswordRequest(string Password);
}
