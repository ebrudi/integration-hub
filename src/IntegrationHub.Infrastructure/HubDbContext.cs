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
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Message>().HasIndex(x => x.IdempotencyKey).IsUnique();
        b.Entity<Message>().Property(x => x.Origin).HasMaxLength(32).HasDefaultValue("Message");
        b.Entity<Message>().HasIndex(x => x.WorkflowExecutionId).IsUnique();
        b.Entity<Message>().ToTable(t => t.HasCheckConstraint("CK_Messages_Origin", "(\"Origin\"='Message' AND \"WorkflowExecutionId\" IS NULL) OR (\"Origin\"='Workflow' AND \"WorkflowExecutionId\" IS NOT NULL)"));
        b.Entity<OutboxMessage>().HasIndex(x => new { x.MessageId, x.Generation, x.Attempt, x.Destination }).IsUnique();
        b.Entity<OutboxMessage>().HasIndex(x => x.PublishedAt);
        b.Entity<OutboxMessage>().HasOne<Message>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Message>().HasIndex(x => new { x.Status, x.CreatedAt });
        b.Entity<Message>().HasMany(x => x.History).WithOne().HasForeignKey(x => x.MessageId);
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<User>().Property(x => x.IsActive).HasDefaultValue(true);
        b.Entity<Partner>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Partner>().Property(x => x.ConnectionProfile).HasMaxLength(100).HasDefaultValue("local-erp-orders");
        b.Entity<Mapping>().HasIndex(x => new { x.Name, x.Version }).IsUnique();
    }
}
