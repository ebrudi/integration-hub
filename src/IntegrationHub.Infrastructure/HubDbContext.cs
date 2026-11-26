using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure;
public sealed class HubDbContext(DbContextOptions<HubDbContext> options) : DbContext(options)
{
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageEvent> MessageEvents => Set<MessageEvent>();
    public DbSet<Mapping> Mappings => Set<Mapping>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuditEntry> Audit => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Message>().HasIndex(x => x.IdempotencyKey).IsUnique();
        b.Entity<Message>().HasIndex(x => new { x.Status, x.CreatedAt });
        b.Entity<Message>().HasMany(x => x.History).WithOne().HasForeignKey(x => x.MessageId);
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<Partner>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Mapping>().HasIndex(x => new { x.Name, x.Version }).IsUnique();
    }
}
