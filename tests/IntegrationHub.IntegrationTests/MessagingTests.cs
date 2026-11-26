using DotNet.Testcontainers.Builders;
using IntegrationHub.Application;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public sealed class MessagingTests
{
    [Fact]
    public async Task DurableOutboxBrokerRecoveryDuplicateSuppressionRetryDeadLetterAndReprocess()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token;
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build();
        await using var rabbit = new ContainerBuilder().WithImage("rabbitmq:4.2.5-alpine")
            .WithEnvironment("RABBITMQ_DEFAULT_USER", "synthetic")
            .WithEnvironment("RABBITMQ_DEFAULT_PASS", "synthetic-broker-test")
            .WithPortBinding(5672, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server startup complete")).Build();
        await Task.WhenAll(postgres.StartAsync(ct), rabbit.StartAsync(ct));
        var options = new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        await using var db = new HubDbContext(options);
        await db.Database.MigrateAsync(ct);
        Assert.False(db.Database.HasPendingModelChanges());
        var settings = new RabbitMqSettings(rabbit.Hostname, "synthetic", "synthetic-broker-test", rabbit.GetMappedPublicPort(5672));
        var message = NewMessage("{\"order\":42}", "outage");
        db.Messages.Add(message);
        MessagingDispatch.Enqueue(db, message);
        await db.SaveChangesAsync(ct);

        // The API persistence boundary does not need a broker. Failed publication leaves the row durable.
        await using (var offline = new RabbitMqTransport(settings with { Port = 1 }))
            Assert.Equal(0, await OutboxPublisher.PublishBatch(db, offline, ct));
        db.ChangeTracker.Clear();
        var retained = await db.Outbox.SingleAsync(ct);
        Assert.Null(retained.PublishedAt);
        Assert.Equal(1, retained.PublishAttempts);

        await using var transport = new RabbitMqTransport(settings);
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
        var published = await db.Outbox.SingleAsync(ct);
        Assert.NotNull(published.PublishedAt);
        // Simulate the confirm/DB-commit crash window by publishing the identical dispatch twice.
        await transport.Publish(published, ct);
        db.ChangeTracker.Clear();
        var processor = new MessageProcessor(db, new TransformationEngine(), new HttpClient(), "http://localhost:1");
        Assert.True(await transport.ConsumeOne(db, processor, ct));
        db.ChangeTracker.Clear();
        Assert.True(await transport.ConsumeOne(db, processor, ct));
        db.ChangeTracker.Clear();
        var completed = await db.Messages.SingleAsync(x => x.Id == message.Id, ct);
        Assert.Equal("Successful", completed.Status);
        Assert.Equal(1, completed.Attempts);

        var failed = NewMessage("<broken", "dead-letter");
        failed.SourceFormat = "XML";
        db.Messages.Add(failed);
        MessagingDispatch.Enqueue(db, failed);
        await db.SaveChangesAsync(ct);
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
        db.ChangeTracker.Clear();
        Assert.True(await transport.ConsumeOne(db, processor, ct));
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            db.ChangeTracker.Clear();
            var retry = await db.Outbox.SingleAsync(x => x.MessageId == failed.Id && x.Destination == $"retry.{attempt}", ct);
            Assert.Equal(attempt + 1, retry.Attempt);
            Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
            var waiting = await transport.Monitor(ct);
            Assert.Equal(1u, waiting.Single(x => x.Name == $"integrationhub.retry.{attempt}.v1").Messages);
            await Until(async () =>
            {
                db.ChangeTracker.Clear();
                return await transport.ConsumeOne(db, processor, ct);
            }, ct);
        }
        db.ChangeTracker.Clear();
        var dead = await db.Messages.SingleAsync(x => x.Id == failed.Id, ct);
        Assert.Equal("DeadLettered", dead.Status);
        Assert.Equal(3, dead.Attempts);
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
        Assert.Equal(1u, (await transport.Monitor(ct)).Single(x => x.Name == RabbitMqTransport.DeadQueue).Messages);
        db.ChangeTracker.Clear();
        Assert.True(await MessagingDispatch.Reprocess(db, failed.Id, "<fixed>true</fixed>", "synthetic-operator", ct));
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
        db.ChangeTracker.Clear();
        Assert.True(await transport.ConsumeOne(db, processor, ct));
        db.ChangeTracker.Clear();
        var recovered = await db.Messages.SingleAsync(x => x.Id == failed.Id, ct);
        Assert.Equal("Successful", recovered.Status);
        Assert.Equal(1, recovered.Attempts);
        Assert.Equal(1, recovered.DispatchGeneration);
        // Old generation cannot mutate the recovered result.
        await processor.Process(recovered, ct, dispatch: new(failed.Id, 0, 1));
        Assert.Equal(1, recovered.Attempts);
        Assert.Equal("Successful", recovered.Status);

        var persisted = NewMessage("{\"restart\":true}", "restart");
        db.Messages.Add(persisted); MessagingDispatch.Enqueue(db, persisted); await db.SaveChangesAsync(ct);
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, transport, ct));
        await transport.DisposeAsync();
        await rabbit.StopAsync(ct);
        var duringOutage = NewMessage("{\"outage\":true}", "real-broker-outage");
        db.Messages.Add(duringOutage); MessagingDispatch.Enqueue(db, duringOutage); await db.SaveChangesAsync(ct);
        await using (var stopped = new RabbitMqTransport(settings))
            Assert.Equal(0, await OutboxPublisher.PublishBatch(db, stopped, ct));
        Assert.Null((await db.Outbox.SingleAsync(x => x.MessageId == duringOutage.Id, ct)).PublishedAt);
        await rabbit.StartAsync(ct);
        await using var restarted = new RabbitMqTransport(settings with { Port = rabbit.GetMappedPublicPort(5672) });
        db.ChangeTracker.Clear();
        await Until(async () =>
        {
            try { return await restarted.ConsumeOne(db, processor, ct); }
            catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException) { return false; }
        }, ct);
        db.ChangeTracker.Clear();
        Assert.Equal("Successful", (await db.Messages.SingleAsync(x => x.Id == persisted.Id, ct)).Status);
        Assert.Equal(1, await OutboxPublisher.PublishBatch(db, restarted, ct));
        db.ChangeTracker.Clear();
        Assert.True(await restarted.ConsumeOne(db, processor, ct));
        db.ChangeTracker.Clear();
        Assert.Equal("Successful", (await db.Messages.SingleAsync(x => x.Id == duringOutage.Id, ct)).Status);
    }

    private static Message NewMessage(string payload, string key) => new()
    {
        Source = "Synthetic", Target = "Synthetic", SourceFormat = "JSON", TargetFormat = "JSON",
        Payload = payload, IdempotencyKey = key, AsyncProcessing = true
    };

    private static async Task Until(Func<Task<bool>> condition, CancellationToken ct)
    {
        while (!await condition()) await Task.Delay(250, ct);
    }
}
