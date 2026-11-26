using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using IntegrationHub.Application;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

if (args.Contains("--health-check"))
{
    using var probe = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(3)
    };
    try
    {
        using var response = await probe.GetAsync("http://localhost:8080/health");
        Environment.ExitCode = response.IsSuccessStatusCode ? 0 : 1;
    }
    catch
    {
        Environment.ExitCode = 1;
    }

    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((_, c) => c.WriteTo.Console());
var key = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt__Key is required.");
if (key.Length < 32)
    throw new InvalidOperationException("JWT signing key must contain at least 32 characters.");
builder.Services.AddDbContext<HubDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Database") ?? throw new InvalidOperationException("Database connection required.")));
builder.Services.AddSingleton<TransformationEngine>();
builder.Services.AddHttpClient("erp", c => c.Timeout = TimeSpan.FromSeconds(10)).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped(sp => new MessageProcessor(sp.GetRequiredService<HubDbContext>(), sp.GetRequiredService<TransformationEngine>(), sp.GetRequiredService<IHttpClientFactory>().CreateClient("erp"), builder.Configuration["ERP:Url"] ?? "http://erp-mock:8080/orders"));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.TokenValidationParameters = new() { ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true, ValidIssuer = "IntegrationHub", ValidAudience = "IntegrationHub", IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ClockSkew = TimeSpan.FromSeconds(15) });
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("Write", p => p.RequireRole("Admin", "Integration Developer"));
    o.AddPolicy("Operate", p => p.RequireRole("Admin", "Integration Developer", "Operator"));
    o.AddPolicy("Admin", p => p.RequireRole("Admin"));
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("api", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new() { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:4280", "http://127.0.0.1:4280").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddOpenApi();
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_100_000);
var app = builder.Build();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    try
    {
        await next();
    }
    catch (Exception ex)when (ex is ArgumentException or System.Xml.XmlException or JsonException or FormatException or OverflowException)
    {
        ctx.Response.StatusCode = 400;
        await ctx.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
    catch (Exception)
    {
        ctx.Response.StatusCode = 500;
        await ctx.Response.WriteAsJsonAsync(new { error = "An internal error occurred." });
    }
});
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HubDbContext>();
    await db.Database.MigrateAsync();
    if (app.Environment.IsDevelopment() && !await db.Users.AnyAsync())
    {
        var password = builder.Configuration["DEMO_PASSWORD"] ?? throw new InvalidOperationException("DEMO_PASSWORD required in Development.");
        if (password.Length < 16)
            throw new InvalidOperationException("Demo password requires 16+ characters.");
        foreach (var(name, role)in new[]
        {
            ("admin", "Admin"),
            ("developer", "Integration Developer"),
            ("operator", "Operator"),
            ("viewer", "Viewer")
        }

        )
            db.Users.Add(new() { Username = name, Role = role, PasswordHash = Passwords.Hash(password) });
        db.Partners.Add(new() { Code = "DEMO-ERP", Name = "Northwind Synthetic ERP", Email = "demo@example.invalid" });
        await db.SaveChangesAsync();
    }
}

app.MapGet("/health", async (HubDbContext db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "Healthy", database = "Healthy" }) : Results.StatusCode(503));
app.MapPost("/api/auth/login", async (LoginRequest req, HubDbContext db) =>
{
    if (string.IsNullOrEmpty(req.Username) || string.IsNullOrEmpty(req.Password) || req.Username.Length > 100 || req.Password.Length > 256)
        return Results.Unauthorized();
    var user = await db.Users.SingleOrDefaultAsync(x => x.Username == req.Username);
    if (user == null || !Passwords.Verify(req.Password, user.PasswordHash))
        return Results.Unauthorized();
    var jwt = new JwtSecurityToken("IntegrationHub", "IntegrationHub", [new Claim(ClaimTypes.Name, user.Username), new Claim(ClaimTypes.Role, user.Role)], expires: DateTime.UtcNow.AddHours(1), signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
    db.Audit.Add(new() { Actor = user.Username, Action = "Login", Resource = "Session" });
    await db.SaveChangesAsync();
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt), username = user.Username, role = user.Role });
}).RequireRateLimiting("login");
var api = app.MapGroup("/api").RequireAuthorization().RequireRateLimiting("api");
api.MapGet("/system/health", async (HubDbContext db) => new { status = await db.Database.CanConnectAsync() ? "Healthy" : "Degraded", database = "PostgreSQL", worker = "Database retry worker", rabbitMq = "Reserved for next phase" });
api.MapGet("/dashboard", async (HubDbContext db) =>
{
    var all = await db.Messages.AsNoTracking().Select(x => new { x.Status, x.CreatedAt, x.DurationMs }).ToListAsync();
    var success = all.Count(x => x.Status == "Successful");
    var daily = Enumerable.Range(0, 7).Select(i => DateTime.UtcNow.Date.AddDays(i - 6)).Select(date => new { date = date.ToString("yyyy-MM-dd"), total = all.Count(x => x.CreatedAt.UtcDateTime.Date == date), successful = all.Count(x => x.CreatedAt.UtcDateTime.Date == date && x.Status == "Successful"), failed = all.Count(x => x.CreatedAt.UtcDateTime.Date == date && x.Status == "Failed") });
    return Results.Ok(new { total = all.Count, successful = success, failed = all.Count(x => x.Status == "Failed"), pending = all.Count(x => x.Status is "Pending" or "Processing"), successRate = all.Count == 0 ? 0 : Math.Round(100d * success / all.Count, 1), averageDurationMs = all.Count == 0 ? 0 : all.Average(x => x.DurationMs), daily, recentMessages = await db.Messages.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync() });
});
api.MapGet("/messages", async (HubDbContext db, string? search, string? status, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(1, page);
    pageSize = Math.Clamp(pageSize, 1, 100);
    var q = db.Messages.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search))
    {
        var s = search.Length > 100 ? search[..100] : search;
        q = q.Where(x => x.Source.Contains(s) || x.Target.Contains(s) || x.CorrelationId.Contains(s));
    }

    if (!string.IsNullOrEmpty(status))
        q = q.Where(x => x.Status == status);
    return Results.Ok(new { items = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(), total = await q.CountAsync(), page, pageSize });
});
api.MapGet("/messages/{id:guid}", async (Guid id, HubDbContext db) => await db.Messages.AsNoTracking().Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id)is { } m ? Results.Ok(m) : Results.NotFound());
api.MapPost("/messages", async (SubmitRequest req, HubDbContext db, MessageProcessor processor, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(req.Source) || string.IsNullOrWhiteSpace(req.Target) || req.Source.Length > 100 || req.Target.Length > 100 || req.Payload == null || req.SourceFormat == null || req.TargetFormat == null || req.Payload.Length > TransformationEngine.MaxCharacters)
        return Results.BadRequest(new { error = "Source/target required (max 100), payload max 1 MB." });
    var idem = string.IsNullOrWhiteSpace(req.IdempotencyKey) ? Guid.NewGuid().ToString() : req.IdempotencyKey;
    if (idem.Length > 100)
        return Results.BadRequest();
    var old = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.IdempotencyKey == idem);
    if (old != null)
        return Results.Ok(old);
    var m = new Message
    {
        Source = req.Source,
        Target = req.Target,
        SourceFormat = req.SourceFormat,
        TargetFormat = req.TargetFormat,
        Payload = req.Payload,
        IdempotencyKey = idem,
        MappingId = req.MappingId,
        SendToErp = req.SendToErp
    };
    m.History.Add(new() { Status = "Pending", Detail = "Received." });
    db.Messages.Add(m);
    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "MessageSubmit", Resource = m.Id.ToString() });
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        db.ChangeTracker.Clear();
        var existing = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.IdempotencyKey == idem);
        if (existing != null)
            return Results.Ok(existing);
        throw;
    }

    await processor.Process(m, correctedPayload: req.Payload);
    return Results.Ok(m);
}).RequireAuthorization("Operate");
api.MapPost("/messages/{id:guid}/retry", async (Guid id, RetryRequest req, HubDbContext db, MessageProcessor processor, ClaimsPrincipal user) =>
{
    var m = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id);
    if (m == null)
        return Results.NotFound();
    if (m.Status != "Failed" || m.Attempts >= 3)
        return Results.Conflict(new { error = "Only failed messages can be retried." });
    if (req.Payload != null)
    {
        if (req.Payload.Length > TransformationEngine.MaxCharacters)
            return Results.BadRequest();
    }

    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "MessageRetry", Resource = id.ToString() });
    await processor.Process(m, correctedPayload: req.Payload);
    return Results.Ok(m);
}).RequireAuthorization("Operate");
api.MapGet("/mappings", async (HubDbContext db) => (await db.Mappings.AsNoTracking().OrderBy(x => x.Name).ThenByDescending(x => x.Version).ToListAsync()).Select(MappingView));
api.MapPost("/mappings", async (MappingRequest req, HubDbContext db, TransformationEngine engine, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length > 100 || req.Rules == null || req.Rules.Count > 200 || req.Rules.Any(x => x == null))
        return Results.BadRequest();
    engine.Map(new System.Text.Json.Nodes.JsonObject(), req.Rules.Select(x => x with { Required = false, Operation = x.Operation == "number" ? "constant" : x.Operation }).ToList());
    var version = (await db.Mappings.Where(x => x.Name == req.Name).MaxAsync(x => (int? )x.Version) ?? 0) + 1;
    var m = new Mapping
    {
        Name = req.Name,
        Version = version,
        RulesJson = JsonSerializer.Serialize(req.Rules)
    };
    db.Mappings.Add(m);
    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "MappingSave", Resource = m.Id.ToString() });
    await db.SaveChangesAsync();
    return Results.Ok(MappingView(m));
}).RequireAuthorization("Write");
api.MapPost("/mappings/preview", (PreviewRequest req, TransformationEngine engine) => req.Rules == null ? Results.BadRequest(new {error="Rules required."}) : Results.Ok(new { output = engine.Transform(req.Payload, req.SourceFormat, "JSON", req.Rules) })).RequireAuthorization("Write");
api.MapGet("/partners", async (HubDbContext db) => await db.Partners.AsNoTracking().OrderBy(x => x.Name).ToListAsync());
api.MapPost("/partners", async (Partner req, HubDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name) || req.Email == null || req.Code.Length > 50 || req.Name.Length > 100 || req.Email.Length > 200)
        return Results.BadRequest();
    req.Id = Guid.NewGuid();
    db.Partners.Add(req);
    await db.SaveChangesAsync();
    return Results.Ok(req);
}).RequireAuthorization("Write");
api.MapGet("/audit", async (HubDbContext db) => await db.Audit.AsNoTracking().OrderByDescending(x => x.At).Take(100).ToListAsync()).RequireAuthorization("Admin");
app.Run();
static object MappingView(Mapping m) => new
{
    m.Id,
    m.Name,
    m.Version,
    rules = JsonSerializer.Deserialize<List<MappingRule>>(m.RulesJson)
};
record LoginRequest(string Username, string Password);
record SubmitRequest(string Source, string Target, string SourceFormat, string TargetFormat, string Payload, string? IdempotencyKey = null, Guid? MappingId = null, bool SendToErp = false);
record RetryRequest(string? Payload = null);
record MappingRequest(string Name, List<MappingRule> Rules);
record PreviewRequest(string Payload, string SourceFormat, List<MappingRule> Rules);
public partial class Program;

