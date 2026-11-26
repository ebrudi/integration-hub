using IntegrationHub.Application;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;
public class PersistenceTests
{
    [Fact]
    public void ModelSnapshotMatchesCurrentModel()
    {
        using var db = new HubDbContextFactory().CreateDbContext([]);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task MigrationPersistsHistoryAndRejectsDuplicateIdempotencyKey()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        await using var db = new HubDbContext(options);
        await db.Database.MigrateAsync();
        var message = new Message
        {
            Source = "Test",
            Target = "Test",
            SourceFormat = "XML",
            TargetFormat = "JSON",
            Payload = "<Order><Id>100</Id></Order>",
            IdempotencyKey = "unique"
        };
        message.History.Add(new() { Status = "Pending", Detail = "Received" });
        db.Messages.Add(message);
        await db.SaveChangesAsync();
        await new MessageProcessor(db, new TransformationEngine(), new HttpClient(), "http://localhost:1/orders").Process(message);
        Assert.Equal("Successful", message.Status);
        Assert.Equal(1, message.Attempts);
        Assert.Contains("100", message.Output);
        db.ChangeTracker.Clear();
        var restored = await db.Messages.Include(x => x.History).SingleAsync();
        Assert.Equal(3, restored.History.Count);
        var failed = new Message
        {
            SourceFormat = "XML",
            TargetFormat = "JSON",
            Payload = "<broken",
            IdempotencyKey = "retry"
        };
        db.Messages.Add(failed);
        await db.SaveChangesAsync();
        var processor = new MessageProcessor(db, new TransformationEngine(), new HttpClient(), "http://localhost:1/orders");
        await processor.Process(failed);
        Assert.Equal("Failed", failed.Status);
        await processor.Process(failed, correctedPayload: "<fixed>yes</fixed>");
        Assert.Equal("Successful", failed.Status);
        Assert.Contains("yes", failed.Output);
        Assert.Equal(2, failed.Attempts);
        var concurrent = new Message
        {
            SourceFormat = "JSON",
            TargetFormat = "XML",
            Payload = "{\"sku\":\"DEMO\"}",
            IdempotencyKey = "concurrent"
        };
        db.Messages.Add(concurrent);
        await db.SaveChangesAsync();
        await using (var first = new HubDbContext(options))
        await using (var second = new HubDbContext(options))
        {
            var a = await first.Messages.Include(x => x.History).SingleAsync(x => x.Id == concurrent.Id);
            var b = await second.Messages.Include(x => x.History).SingleAsync(x => x.Id == concurrent.Id);
            await Task.WhenAll(new MessageProcessor(first, new TransformationEngine(), new HttpClient(), "http://localhost:1").Process(a), new MessageProcessor(second, new TransformationEngine(), new HttpClient(), "http://localhost:1").Process(b));
        }

        db.ChangeTracker.Clear();
        Assert.Equal(1, (await db.Messages.SingleAsync(x => x.Id == concurrent.Id)).Attempts);
        db.Messages.Add(new() { IdempotencyKey = "unique" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void PasswordHashUsesSaltAndVerifies()
    {
        var hash = Passwords.Hash("synthetic-long-password");
        Assert.True(Passwords.Verify("synthetic-long-password", hash));
        Assert.False(Passwords.Verify("bad", hash));
        Assert.NotEqual(hash, Passwords.Hash("synthetic-long-password"));
    }
}
