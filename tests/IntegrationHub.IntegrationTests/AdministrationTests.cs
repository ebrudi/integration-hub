using System.Security.Claims;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Testcontainers.PostgreSql;

namespace IntegrationHub.IntegrationTests;

public sealed class AdministrationTests
{
    [Fact]
    public void ProductionRejectsDemoUsersAndTokensRevokeOnSecurityChanges()
    {
        var user = new User { Username = "synthetic-admin", Role = "Admin", IsDevelopmentDemo = true };
        var principal = Principal(user);
        Assert.True(UserSecurity.CanLogin(user, true));
        Assert.False(UserSecurity.CanLogin(user, false));
        Assert.False(UserSecurity.TokenCurrent(user, principal, false));
        user.IsDevelopmentDemo = false;
        Assert.True(UserSecurity.TokenCurrent(user, principal, false));
        user.IsActive = false;
        Assert.False(UserSecurity.TokenCurrent(user, principal, false));
        user.IsActive = true; user.SecurityVersion++;
        Assert.False(UserSecurity.TokenCurrent(user, principal, false));
        principal = Principal(user); user.Role = "Viewer";
        Assert.False(UserSecurity.TokenCurrent(user, principal, false));
        Assert.False(UserSecurity.TokenCurrent(user, new(new ClaimsIdentity([new Claim(ClaimTypes.Name, user.Username), new Claim(ClaimTypes.Role, user.Role)])), false));
        Assert.False(UserSecurity.ValidUsername("synthetic üser"));
        Assert.False(UserSecurity.ValidUsername("a"));
        Assert.True(UserSecurity.ValidUsername("synthetic.user-01"));
        Assert.False(UserSecurity.ValidRole("admin"));
        Assert.False(UserSecurity.ValidPassword(new string('x', 15)));
        Assert.False(UserSecurity.ValidPassword(new string('x', 257)));
        Assert.True(UserSecurity.ValidPassword(new string('x', 16)));
    }

    [Fact]
    public async Task AdditiveMigrationMarksExistingDemoAndPreservesPartnersAndAccounts()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:17.9-alpine").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<HubDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        await using var db = new HubDbContext(options);
        var migrator = db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>();
        // Existing migration IDs use a twelve-digit timestamp; EF's named-target resolver
        // strips a fourteen-digit prefix. Preserve applied IDs and use its derived name here.
        var previous = db.Database.GetMigrations().Single(x => x.EndsWith("_DurableMessaging", StringComparison.Ordinal));
        await migrator.MigrateAsync(previous[15..]);
        // Insert through SQL because the new CLR model deliberately includes columns absent at this checkpoint.
        var demo = Guid.NewGuid(); var owner = Guid.NewGuid(); var partner = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Users\" (\"Id\",\"Username\",\"PasswordHash\",\"Role\") VALUES ({demo}, 'admin', 'synthetic-never-login', 'Admin'), ({owner}, 'synthetic-owner', 'synthetic-never-login', 'Admin')");
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Partners\" (\"Id\",\"Code\",\"Name\",\"Email\",\"IsActive\",\"MessageTypes\") VALUES ({partner}, 'SYNTHETIC', 'Synthetic', 'demo@example.invalid', TRUE, 'JSON')");
        await db.Database.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());
        var migratedDemo = await db.Users.SingleAsync(x => x.Id == demo);
        Assert.True(migratedDemo.IsDevelopmentDemo);
        Assert.True(migratedDemo.IsActive);
        Assert.False(UserSecurity.CanLogin(migratedDemo, false));
        var migratedOwner = await db.Users.SingleAsync(x => x.Id == owner);
        Assert.False(migratedOwner.IsDevelopmentDemo);
        Assert.True(UserSecurity.CanLogin(migratedOwner, false));
        Assert.Equal(0, migratedOwner.SecurityVersion);
        var migratedPartner = await db.Partners.SingleAsync(x => x.Id == partner);
        Assert.Null(migratedPartner.MappingId); Assert.Null(migratedPartner.WorkflowId);
        Assert.Equal("local-erp-orders", migratedPartner.ConnectionProfile);
    }

    private static ClaimsPrincipal Principal(User user) => new(new ClaimsIdentity([
        new Claim(ClaimTypes.Name, user.Username), new Claim(ClaimTypes.Role, user.Role), new Claim("sv", user.SecurityVersion.ToString())], "synthetic"));
}
