using IntegrationHub.Application;
using IntegrationHub.Infrastructure;
using Microsoft.EntityFrameworkCore;

if (args.Contains("--health-check"))
{
    var path = Path.Combine(Path.GetTempPath(), "integrationhub-worker-heartbeat");
    Environment.ExitCode = File.Exists(path) && DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < TimeSpan.FromSeconds(30) ? 0 : 1;
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDbContext<HubDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Database")));
builder.Services.AddSingleton<TransformationEngine>();
builder.Services.AddHttpClient("erp", c => c.Timeout = TimeSpan.FromSeconds(10)).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped(sp => new MessageProcessor(sp.GetRequiredService<HubDbContext>(), sp.GetRequiredService<TransformationEngine>(), sp.GetRequiredService<IHttpClientFactory>().CreateClient("erp"), builder.Configuration["ERP:Url"] ?? "http://erp-mock:8080/orders"));
builder.Services.AddHostedService<RetryWorker>();
await builder.Build().RunAsync();
sealed class RetryWorker(IServiceScopeFactory scopes, ILogger<RetryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<HubDbContext>();
                var now = DateTimeOffset.UtcNow;
                var messages = await db.Messages.Include(x => x.History).Where(x => x.Status == "Pending" || (x.Status == "Failed" && x.Attempts < 3 && x.NextAttemptAt <= now)).Take(10).ToListAsync(stoppingToken);
                foreach (var m in messages)
                    await scope.ServiceProvider.GetRequiredService<MessageProcessor>().Process(m, stoppingToken);
                await File.WriteAllTextAsync(Path.Combine(Path.GetTempPath(), "integrationhub-worker-heartbeat"), DateTimeOffset.UtcNow.ToString("O"), stoppingToken);
            }
            catch (Exception ex)when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Retry poll failed: {Type}", ex.GetType().Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}

