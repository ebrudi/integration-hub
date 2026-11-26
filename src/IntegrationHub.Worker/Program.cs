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
if (!string.IsNullOrWhiteSpace(builder.Configuration["RabbitMQ:Host"]))
{
    builder.Services.AddSingleton(new RabbitMqSettings(builder.Configuration["RabbitMQ:Host"]!, builder.Configuration["RabbitMQ:Username"] ?? "integrationhub", builder.Configuration["RabbitMQ:Password"] ?? "", int.TryParse(builder.Configuration["RabbitMQ:Port"], out var port) ? port : 5672));
    builder.Services.AddHostedService<BrokerWorker>();
}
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
                var messages = await db.Messages.Include(x => x.History).Where(x => x.Origin == "Message" && !x.AsyncProcessing && (x.Status == "Pending" || (x.Status == "Failed" && x.Attempts < 3 && x.NextAttemptAt <= now))).Take(10).ToListAsync(stoppingToken);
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

sealed class BrokerWorker(IServiceScopeFactory scopes, RabbitMqSettings settings, ILogger<BrokerWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await using var transport = new RabbitMqTransport(settings);
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    using var scope = scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<HubDbContext>();
                    await OutboxPublisher.PublishBatch(db, transport, stoppingToken);
                    db.ChangeTracker.Clear();
                    var consumed = await transport.ConsumeOne(db, scope.ServiceProvider.GetRequiredService<MessageProcessor>(), stoppingToken);
                    await Task.Delay(consumed ? TimeSpan.FromMilliseconds(50) : TimeSpan.FromSeconds(1), stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Broker connection unavailable ({Type}); durable outbox retained, reconnecting.", ex.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
