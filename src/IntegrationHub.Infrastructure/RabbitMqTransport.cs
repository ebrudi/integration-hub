using System.Text.Json;
using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace IntegrationHub.Infrastructure;

public sealed record RabbitMqSettings(string Host, string Username, string Password, int Port = 5672);
public sealed record QueueCount(string Name, uint Messages, uint Consumers);

// Each transport is owned by a single loop. Channels are never concurrently shared.
public sealed class RabbitMqTransport(RabbitMqSettings settings) : IAsyncDisposable
{
    public const string Exchange = "integrationhub.dispatch.v1";
    public const string DeadExchange = "integrationhub.dead.v1";
    public const string ProcessingQueue = "integrationhub.processing.v1";
    public const string DeadQueue = "integrationhub.dead.v1";
    public static readonly string[] QueueNames = [ProcessingQueue, "integrationhub.retry.1.v1", "integrationhub.retry.2.v1", DeadQueue];
    private IConnection? connection;
    private IChannel? channel;

    public async Task Connect(CancellationToken ct)
    {
        if (channel?.IsOpen == true) return;
        await DisposeAsync();
        var factory = new ConnectionFactory
        {
            HostName = settings.Host, UserName = settings.Username, Password = settings.Password, Port = settings.Port,
            AutomaticRecoveryEnabled = false, RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
            RequestedHeartbeat = TimeSpan.FromSeconds(10), ClientProvidedName = "integrationhub-durable-dispatch"
        };
        connection = await factory.CreateConnectionAsync(ct);
        channel = await connection.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(DeadExchange, ExchangeType.Direct, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(DeadQueue, durable: true, exclusive: false, autoDelete: false, arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum" }, cancellationToken: ct);
        await channel.QueueBindAsync(DeadQueue, DeadExchange, "dead", cancellationToken: ct);
        await channel.QueueDeclareAsync(ProcessingQueue, true, false, false, new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = DeadExchange, ["x-dead-letter-routing-key"] = "dead",
            ["x-queue-type"] = "quorum", ["x-dead-letter-strategy"] = "at-least-once", ["x-overflow"] = "reject-publish",
            // DB/connectivity redeliveries are not processing attempts; the database enforces the three-attempt budget.
            ["x-delivery-limit"] = -1
        }, cancellationToken: ct);
        await channel.QueueBindAsync(ProcessingQueue, Exchange, "process", cancellationToken: ct);
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var name = $"integrationhub.retry.{attempt}.v1";
            await channel.QueueDeclareAsync(name, true, false, false, new Dictionary<string, object?>
            {
                ["x-message-ttl"] = (int)(Math.Pow(2, attempt) * 5000),
                ["x-dead-letter-exchange"] = Exchange, ["x-dead-letter-routing-key"] = "process",
                ["x-queue-type"] = "quorum", ["x-dead-letter-strategy"] = "at-least-once", ["x-overflow"] = "reject-publish"
            }, cancellationToken: ct);
            await channel.QueueBindAsync(name, Exchange, $"retry.{attempt}", cancellationToken: ct);
        }
        await channel.BasicQosAsync(0, 1, false, ct);
    }

    public async Task Publish(OutboxMessage message, CancellationToken ct)
    {
        await Connect(ct);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var properties = new BasicProperties
        {
            Persistent = true, MessageId = message.Id.ToString(), CorrelationId = message.CorrelationId,
            ContentType = "application/json", Type = "IntegrationHub.Dispatch.v1"
        };
        var body = JsonSerializer.SerializeToUtf8Bytes(new DispatchEnvelope(message.MessageId, message.Generation, message.Attempt));
        // Await waits for the broker confirm; mandatory returns are surfaced as publish failures.
        await channel!.BasicPublishAsync(message.Destination == "dead" ? DeadExchange : Exchange,
            message.Destination, mandatory: true, properties, body, timeout.Token);
    }

    public async Task<bool> ConsumeOne(HubDbContext db, MessageProcessor processor, CancellationToken ct)
    {
        await Connect(ct);
        var delivery = await channel!.BasicGetAsync(ProcessingQueue, autoAck: false, ct);
        if (delivery == null) return false;
        try
        {
            if (delivery.Body.Length > 4096)
            {
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, ct);
                return true;
            }
            DispatchEnvelope? envelope;
            try { envelope = JsonSerializer.Deserialize<DispatchEnvelope>(delivery.Body.Span, new JsonSerializerOptions { MaxDepth = 4 }); }
            catch (JsonException) { envelope = null; }
            if (envelope == null || envelope.MessageId == Guid.Empty || envelope.Generation < 0 || envelope.Attempt is < 1 or > 3)
            {
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, ct);
                return true;
            }
            var message = await db.Messages.Include(x => x.History).SingleOrDefaultAsync(x => x.Id == envelope.MessageId, ct);
            if (message != null) await processor.Process(message, ct, dispatch: envelope);
            // Process commits the result and the next retry/dead-letter outbox atomically before ACK.
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, ct);
            return true;
        }
        catch
        {
            if (channel.IsOpen) await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, CancellationToken.None);
            throw;
        }
    }

    public async Task<IReadOnlyList<QueueCount>> Monitor(CancellationToken ct)
    {
        await Connect(ct);
        var counts = new List<QueueCount>();
        foreach (var name in QueueNames)
        {
            var queue = await channel!.QueueDeclarePassiveAsync(name, ct);
            counts.Add(new(name, queue.MessageCount, queue.ConsumerCount));
        }
        return counts;
    }

    public async ValueTask DisposeAsync()
    {
        if (channel != null) { await channel.DisposeAsync(); channel = null; }
        if (connection != null) { await connection.DisposeAsync(); connection = null; }
    }
}

public static class OutboxPublisher
{
    public static async Task<int> PublishBatch(HubDbContext db, RabbitMqTransport transport, CancellationToken ct)
    {
        var sent = 0;
        // Row locks prevent competing workers from publishing the same record concurrently.
        // A crash after confirm but before commit can redeliver; the processor dispatch identity suppresses it.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.Outbox.FromSqlRaw("SELECT * FROM \"Outbox\" WHERE \"PublishedAt\" IS NULL ORDER BY \"CreatedAt\" LIMIT 25 FOR UPDATE SKIP LOCKED").ToListAsync(ct);
        foreach (var row in rows)
        {
            row.PublishAttempts++;
            try
            {
                await transport.Publish(row, ct);
                row.PublishedAt = DateTimeOffset.UtcNow;
                row.LastError = null;
                sent++;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                row.LastError = "Broker publish was not confirmed; retained for retry.";
                break;
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return sent;
    }
}
