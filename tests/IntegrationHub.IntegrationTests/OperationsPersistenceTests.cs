using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Operations;
using IntegrationHub.Infrastructure.Workflows;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public class OperationsPersistenceTests
{
    [Fact]
    public async Task AdditiveSchemaVersionsAndScheduleLeasesSurviveReconnect()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build(); await postgres.StartAsync(); var connection = postgres.GetConnectionString();
        await using (var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(connection).Options))
        { await hub.Database.MigrateAsync(); hub.Partners.Add(new() { Code = "PRESERVED", Name = "Synthetic retained partner" }); await hub.SaveChangesAsync(); }
        await using (var wf = new WorkflowDbContext(new DbContextOptionsBuilder<WorkflowDbContext>().UseNpgsql(connection, x => x.MigrationsHistoryTable("__WorkflowMigrationsHistory")).Options)) await wf.Database.MigrateAsync();
        var options = new DbContextOptionsBuilder<OperationsDbContext>().UseNpgsql(connection, x => x.MigrationsHistoryTable("__OperationsMigrationsHistory")).Options;
        Guid scheduleId;
        await using (var db = new OperationsDbContext(options))
        {
            Assert.False(db.Database.HasPendingModelChanges()); await db.Database.MigrateAsync();
            db.Schemas.Add(new() { Name = "Order", Version = 1, Definition = "{}" });
            var schedule = new ScheduleRecord { Name = "Synthetic interval", WorkflowId = Guid.NewGuid(), NextRunAt = DateTimeOffset.UtcNow, LeaseUntil = DateTimeOffset.UtcNow.AddSeconds(90) }; scheduleId = schedule.Id;
            db.Schedules.Add(schedule); db.Runs.Add(new() { ScheduleId = scheduleId }); await db.SaveChangesAsync();
            db.Schemas.Add(new() { Name = "Order", Version = 1, Definition = "{}" }); await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        await using (var db = new OperationsDbContext(options))
        {
            Assert.Single(await db.Schemas.ToListAsync()); Assert.Single(await db.Runs.Where(x => x.ScheduleId == scheduleId).ToListAsync());
            Assert.True((await db.Schedules.SingleAsync()).LeaseUntil > DateTimeOffset.UtcNow);
            await using var tx = await db.Database.BeginTransactionAsync(); await db.Schedules.FromSqlInterpolated($"SELECT * FROM \"Schedules\" WHERE \"Id\"={scheduleId} FOR UPDATE").SingleAsync();
            await using var competing = new OperationsDbContext(options); Assert.Empty(await competing.Schedules.FromSqlInterpolated($"SELECT * FROM \"Schedules\" WHERE \"Id\"={scheduleId} FOR UPDATE SKIP LOCKED").ToListAsync());
        }
        await using (var hub = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(connection).Options)) Assert.Equal("PRESERVED", (await hub.Partners.SingleAsync()).Code);
    }
}
