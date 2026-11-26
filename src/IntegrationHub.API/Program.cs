using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using IntegrationHub.Application;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.API.Modules;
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
if (!builder.Environment.IsDevelopment() && key.StartsWith("development-only-", StringComparison.Ordinal))
    throw new InvalidOperationException("A private deployment signing key is required outside Development.");
builder.Services.AddDbContext<HubDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Database") ?? throw new InvalidOperationException("Database connection required.")));
builder.Services.AddSingleton<TransformationEngine>();
builder.Services.AddHttpClient("erp", c => c.Timeout = TimeSpan.FromSeconds(10)).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped(sp => new MessageProcessor(sp.GetRequiredService<HubDbContext>(), sp.GetRequiredService<TransformationEngine>(), sp.GetRequiredService<IHttpClientFactory>().CreateClient("erp"), builder.Configuration["ERP:Url"] ?? "http://erp-mock:8080/orders"));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new() { ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true, ValidIssuer = "IntegrationHub", ValidAudience = "IntegrationHub", IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), ClockSkew = TimeSpan.FromSeconds(15) };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<HubDbContext>();
            var username = context.Principal?.Identity?.Name;
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Username == username, context.HttpContext.RequestAborted);
            if (context.Principal == null || !UserSecurity.TokenCurrent(user, context.Principal, builder.Environment.IsDevelopment()))
                context.Fail("Session is no longer valid.");
        }
    };
});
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
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.MaxDepth = 160); // Bounded XML infosets carry explicit child arrays; codecs enforce their own tighter limits.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_100_000);
builder.Services.AddWorkflowModule(builder.Configuration);
builder.Services.AddOperationsModule(builder.Configuration);
builder.Services.AddRetentionExecution();
builder.Services.AddProtocolModule(builder.Configuration);
var app = builder.Build();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    try
    {
        await next();
    }
    catch (BadHttpRequestException ex)
    {
        ctx.Response.StatusCode = ex.StatusCode;
        await ctx.Response.WriteAsJsonAsync(new { error = "Invalid or oversized request body." });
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
        if (!UserSecurity.ValidPassword(password))
            throw new InvalidOperationException("Demo password requires 16+ characters.");
        foreach (var(name, role)in new[]
        {
            ("admin", "Admin"),
            ("developer", "Integration Developer"),
            ("operator", "Operator"),
            ("viewer", "Viewer")
        }

        )
            db.Users.Add(new() { Username = name, Role = role, PasswordHash = Passwords.Hash(password), IsDevelopmentDemo = true });
        db.Partners.Add(new() { Code = "DEMO-ERP", Name = "Northwind Synthetic ERP", Email = "demo@example.invalid" });
        await db.SaveChangesAsync();
    }
}

await app.InitializeWorkflowModule();
await app.InitializeOperationsModule();
app.MapGet("/health", async (HubDbContext db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "Healthy", database = "Healthy" }) : Results.StatusCode(503));
app.MapPost("/api/auth/login", async (LoginRequest req, HubDbContext db) =>
{
    if (string.IsNullOrEmpty(req.Username) || string.IsNullOrEmpty(req.Password) || req.Username.Any(char.IsControl) || req.Username.Length > 100 || req.Password.Length > 256)
        return Results.Unauthorized();
    var user = await db.Users.SingleOrDefaultAsync(x => x.Username == req.Username);
    if (!UserSecurity.CanLogin(user, app.Environment.IsDevelopment()) || !Passwords.Verify(req.Password, user!.PasswordHash))
        return Results.Unauthorized();
    var jwt = new JwtSecurityToken("IntegrationHub", "IntegrationHub", [new Claim(ClaimTypes.Name, user!.Username), new Claim(ClaimTypes.Role, user.Role), new Claim("sv", user.SecurityVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))], expires: DateTime.UtcNow.AddHours(1), signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
    db.Audit.Add(new() { Actor = user.Username, Action = "Login", Resource = "Session" });
    await db.SaveChangesAsync();
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt), username = user.Username, role = user.Role });
}).RequireRateLimiting("login");
var api = app.MapGroup("/api").RequireAuthorization().RequireRateLimiting("api");
api.MapGet("/system/health", async (HubDbContext db) => new { status = await db.Database.CanConnectAsync() ? "Healthy" : "Degraded", database = "PostgreSQL", worker = "Durable broker/outbox and legacy retry worker", rabbitMq = "See /api/queues for live broker state" });
api.MapGet("/queues", async (HubDbContext db, CancellationToken ct) =>
{
    var available = false;
    IReadOnlyList<QueueCount> queues = [];
    try
    {
        var host = builder.Configuration["RabbitMQ:Host"];
        if (!string.IsNullOrWhiteSpace(host))
        {
            await using var broker = new RabbitMqTransport(new(host, builder.Configuration["RabbitMQ:Username"] ?? "integrationhub", builder.Configuration["RabbitMQ:Password"] ?? "", int.TryParse(builder.Configuration["RabbitMQ:Port"], out var port) ? port : 5672));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(7));
            queues = await broker.Monitor(timeout.Token);
            available = true;
        }
    }
    catch (Exception) when (!ct.IsCancellationRequested) { }
    return Results.Ok(new { available, queues, outboxPending = await db.Outbox.CountAsync(x => x.PublishedAt == null, ct), deadLettered = await db.Messages.CountAsync(x => x.Status == "DeadLettered", ct) });
});
api.MapGet("/messages/dead-letters", async (HubDbContext db, ClaimsPrincipal user, int page = 1, int pageSize = 20) =>
{
    page = Math.Clamp(page, 1, 10000); pageSize = Math.Clamp(pageSize, 1, 100);
    var query = db.Messages.AsNoTracking().Where(x => x.Status == "DeadLettered");
    return Results.Ok(new { items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).Select(MessageViews.Summary).ToListAsync(), total = await query.CountAsync(), page, pageSize });
});
api.MapPost("/messages/{id:guid}/reprocess", async (Guid id, RetryRequest req, HubDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
{
    if (req.Payload?.Length > TransformationEngine.MaxCharacters || req.Payload?.Contains('\0') == true) return Results.BadRequest();
    if (!await db.Messages.AnyAsync(x => x.Id == id, ct)) return Results.NotFound();
    if (!await MessagingDispatch.Reprocess(db, id, req.Payload, user.Identity?.Name ?? "", ct)) return Results.Conflict(new { error = "Only asynchronous failed or dead-lettered messages can be reprocessed." });
    return Results.Accepted($"/api/messages/{id}", MessageViews.For(await db.Messages.AsNoTracking().Include(x => x.History).SingleAsync(x => x.Id == id, ct), user));
}).RequireAuthorization("Operate");
api.MapGet("/dashboard", async (HubDbContext db, ClaimsPrincipal user) =>
{
    var groups = await db.Messages.AsNoTracking().GroupBy(x => x.Status).Select(g => new { Status = g.Key, Count = g.LongCount(), Duration = g.Sum(x => x.DurationMs) }).ToListAsync();
    var total = groups.Sum(x => x.Count); var success = groups.Where(x => x.Status == "Successful").Sum(x => x.Count);
    var firstDay = DateTime.UtcNow.Date.AddDays(-6); var since = new DateTimeOffset(firstDay, TimeSpan.Zero);
    var buckets = await db.Database.SqlQuery<DailyActivity>($"""
        SELECT ("CreatedAt" AT TIME ZONE 'UTC')::date AS "Day", count(*) AS "Total",
          count(*) FILTER (WHERE "Status"='Successful') AS "Successful",
          count(*) FILTER (WHERE "Status" IN ('Failed','DeadLettered')) AS "Failed"
        FROM "Messages" WHERE "CreatedAt">={since}
        GROUP BY ("CreatedAt" AT TIME ZONE 'UTC')::date
        """).ToListAsync();
    var daily = Enumerable.Range(0, 7).Select(i => firstDay.AddDays(i)).Select(date => { var bucket = buckets.SingleOrDefault(x => x.Day == DateOnly.FromDateTime(date)); return new { date = date.ToString("yyyy-MM-dd"), total = bucket?.Total ?? 0, successful = bucket?.Successful ?? 0, failed = bucket?.Failed ?? 0 }; });
    return Results.Ok(new { total, successful = success, failed = groups.Where(x => x.Status is "Failed" or "DeadLettered").Sum(x => x.Count), pending = groups.Where(x => x.Status is "Pending" or "Processing").Sum(x => x.Count), successRate = total == 0 ? 0 : Math.Round(100d * success / total, 1), averageDurationMs = total == 0 ? 0 : (double)groups.Sum(x => x.Duration) / total, daily, recentMessages = await db.Messages.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(8).Select(MessageViews.Summary).ToListAsync() });
});
api.MapGet("/messages", async (HubDbContext db, ClaimsPrincipal user, string? search, string? status, DateTimeOffset? createdFrom, DateTimeOffset? createdTo, int page = 1, int pageSize = 20) =>
{
    page = Math.Clamp(page, 1, 10000);
    pageSize = Math.Clamp(pageSize, 1, 100);
    var q = db.Messages.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(search))
    {
        var s = search.Length > 100 ? search[..100] : search;
        q = q.Where(x => x.Source.Contains(s) || x.Target.Contains(s) || x.CorrelationId.Contains(s));
    }

    if (!string.IsNullOrEmpty(status))
        q = q.Where(x => x.Status == status);
    if (createdFrom.HasValue) q = q.Where(x => x.CreatedAt >= createdFrom.Value.ToUniversalTime());
    if (createdTo.HasValue) q = q.Where(x => x.CreatedAt <= createdTo.Value.ToUniversalTime());
    return Results.Ok(new { items = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).Select(MessageViews.Summary).ToListAsync(), total = await q.CountAsync(), page, pageSize });
});
api.MapGet("/messages/{id:guid}", async (Guid id, HubDbContext db, ClaimsPrincipal user) => await db.Messages.AsNoTracking().Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id)is { } m ? Results.Ok(MessageViews.For(m, user)) : Results.NotFound());
api.MapGet("/messages/{id:guid}/payload", async (Guid id, HubDbContext db, ClaimsPrincipal user) =>
{
    var message = await db.Messages.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    if (message is null) return Results.NotFound();
    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "PayloadReveal", Resource = id.ToString() }); await db.SaveChangesAsync();
    return Results.Ok(new { message.Payload, message.Output, PayloadMasked = false, PayloadAccess = true });
}).RequireAuthorization("Write");
api.MapPost("/messages", async (SubmitRequest req, HubDbContext db, MessageProcessor processor, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(req.Source) || string.IsNullOrWhiteSpace(req.Target) || req.Source.Any(char.IsControl) || req.Target.Any(char.IsControl) || req.Source.Length > 100 || req.Target.Length > 100 || req.Payload == null || req.Payload.Contains('\0') || req.SourceFormat == null || req.TargetFormat == null || req.Payload.Length > TransformationEngine.MaxCharacters)
        return Results.BadRequest(new { error = "Source/target required (max 100), payload max 1 MB." });
    if (!new[] { "XML", "JSON", "CSV" }.Contains(req.SourceFormat.ToUpperInvariant()) || !new[] { "XML", "JSON", "CSV" }.Contains(req.TargetFormat.ToUpperInvariant())) return Results.BadRequest(new { error = "Message processing supports XML, JSON and CSV. Use the scoped EDI inspector for EDI profiles." });
    var idem = string.IsNullOrWhiteSpace(req.IdempotencyKey) ? Guid.NewGuid().ToString() : req.IdempotencyKey;
    if (idem.Length > 100 || idem.Any(char.IsControl))
        return Results.BadRequest();
    var old = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.IdempotencyKey == idem);
    if (old != null)
        return Results.Ok(MessageViews.For(old, user));
    var relatedPartners = await db.Partners.AsNoTracking().Where(x => x.Code == req.Target || x.Code == req.Source).ToListAsync();
    if (relatedPartners.Any(x => !x.IsActive)) return Results.Conflict(new { error = "Partner is inactive." });
    var relatedPartner = relatedPartners.FirstOrDefault(x => x.Code == req.Target) ?? relatedPartners.FirstOrDefault();
    var m = new Message
    {
        Source = req.Source,
        Target = req.Target,
        SourceFormat = req.SourceFormat.ToUpperInvariant(),
        TargetFormat = req.TargetFormat.ToUpperInvariant(),
        Payload = req.Payload,
        IdempotencyKey = idem,
        MappingId = req.MappingId ?? relatedPartner?.MappingId,
        SendToErp = req.SendToErp,
        AsyncProcessing = req.AsyncProcessing
    };
    m.History.Add(new() { Status = "Pending", Detail = "Received." });
    db.Messages.Add(m);
    if (m.AsyncProcessing) MessagingDispatch.Enqueue(db, m);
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
            return Results.Ok(MessageViews.For(existing, user));
        throw;
    }

    if (m.AsyncProcessing) return Results.Accepted($"/api/messages/{m.Id}", MessageViews.For(m, user));
    await processor.Process(m, correctedPayload: req.Payload);
    return Results.Ok(MessageViews.For(m, user));
}).RequireAuthorization("Operate");
api.MapPost("/messages/{id:guid}/retry", async (Guid id, RetryRequest req, HubDbContext db, MessageProcessor processor, ClaimsPrincipal user) =>
{
    var m = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.Id == id);
    if (m == null)
        return Results.NotFound();
    if (m.Origin == "Workflow") return Results.Conflict(new { error = "Run the saved workflow version to create a new workflow execution; message retry is unavailable for workflow history." });
    if (m.AsyncProcessing)
    {
        if (req.Payload?.Length > TransformationEngine.MaxCharacters || req.Payload?.Contains('\0') == true) return Results.BadRequest();
        db.ChangeTracker.Clear();
        if (!await MessagingDispatch.Reprocess(db, id, req.Payload, user.Identity?.Name ?? "", CancellationToken.None)) return Results.Conflict(new { error = "Only failed or dead-lettered asynchronous messages can be reprocessed." });
        return Results.Accepted($"/api/messages/{id}", MessageViews.For(await db.Messages.AsNoTracking().Include(x => x.History).SingleAsync(x => x.Id == id), user));
    }
    if (m.Status != "Failed" || m.Attempts >= 3)
        return Results.Conflict(new { error = "Only failed messages can be retried." });
    if (req.Payload != null)
    {
        if (req.Payload.Length > TransformationEngine.MaxCharacters)
            return Results.BadRequest();
    }

    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "MessageRetry", Resource = id.ToString() });
    await processor.Process(m, correctedPayload: req.Payload);
    return Results.Ok(MessageViews.For(m, user));
}).RequireAuthorization("Operate");
api.MapGet("/mappings", async (HubDbContext db) => (await db.Mappings.AsNoTracking().OrderBy(x => x.Name).ThenByDescending(x => x.Version).ToListAsync()).Select(MappingView));
api.MapPost("/mappings", async (MappingRequest req, HubDbContext db, TransformationEngine engine, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length > 100 || req.Rules == null || req.Rules.Count > 200 || req.Rules.Any(x => x == null))
        return Results.BadRequest();
    engine.ValidateRules(req.Rules);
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
api.MapPost("/partners", async (Partner req, HubDbContext db, IntegrationHub.Infrastructure.Workflows.WorkflowDbContext workflows, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name) || req.Email == null || req.Code.Length > 50 || req.Name.Length > 100 || req.Email.Length > 200)
        return Results.BadRequest();
    if (await PartnerEndpoints.ValidatePartner(req, db, workflows) is { } error) return Results.BadRequest(new { error });
    req.Id = Guid.NewGuid();
    db.Partners.Add(req);
    db.Audit.Add(new() { Actor = user.Identity?.Name ?? "", Action = "PartnerCreate", Resource = req.Id.ToString() });
    try { await db.SaveChangesAsync(); }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(new { error = "Partner code already exists." }); }
    return Results.Ok(req);
}).RequireAuthorization("Write");
api.MapGet("/audit", async (HubDbContext db, string? search, DateTimeOffset? from, DateTimeOffset? to, int limit = 100) =>
{
    if (search?.Length > 100 || from > to) return Results.BadRequest();
    var query = db.Audit.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Actor.Contains(search) || x.Action.Contains(search) || x.Resource.Contains(search));
    if (from.HasValue) query = query.Where(x => x.At >= from.Value);
    if (to.HasValue) query = query.Where(x => x.At <= to.Value);
    return Results.Ok(await query.OrderByDescending(x => x.At).Take(Math.Clamp(limit, 1, 200)).ToListAsync());
}).RequireAuthorization("Admin");
app.MapWorkflowEndpoints();
app.MapEdiEndpoints();
app.MapProtocolEndpoints();
app.MapOperationsEndpoints();
app.MapRetentionExecution();
app.MapXmlRoundtripEndpoints();
app.MapPartnerExtensions();
app.MapUserEndpoints();
app.Run();
static object MappingView(Mapping m) => new
{
    m.Id,
    m.Name,
    m.Version,
    rules = JsonSerializer.Deserialize<List<MappingRule>>(m.RulesJson)
};
record LoginRequest(string Username, string Password);
record SubmitRequest(string Source, string Target, string SourceFormat, string TargetFormat, string Payload, string? IdempotencyKey = null, Guid? MappingId = null, bool SendToErp = false, bool AsyncProcessing = false);
record RetryRequest(string? Payload = null);
record MappingRequest(string Name, List<MappingRule> Rules);
record PreviewRequest(string Payload, string SourceFormat, List<MappingRule> Rules);
public partial class Program;
