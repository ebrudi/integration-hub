using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure.Workflows;

public sealed class WorkflowDbContext(DbContextOptions<WorkflowDbContext> options) : DbContext(options)
{
    public DbSet<WorkflowDefinitionRecord> Definitions => Set<WorkflowDefinitionRecord>();
    public DbSet<WorkflowExecutionRecord> Executions => Set<WorkflowExecutionRecord>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<WorkflowDefinitionRecord>(e => { e.ToTable("WorkflowDefinitions"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.GraphJson).IsRequired(); e.HasIndex(x => new { x.Name, x.Version }).IsUnique(); });
        b.Entity<WorkflowExecutionRecord>(e => { e.ToTable("WorkflowExecutions"); e.HasKey(x => x.Id); e.Property(x => x.Actor).HasMaxLength(100).IsRequired(); e.Property(x => x.Status).HasMaxLength(32).IsRequired(); e.Property(x => x.ResultsJson).IsRequired(); e.HasIndex(x => new { x.WorkflowId, x.StartedAt }); e.HasOne<WorkflowDefinitionRecord>().WithMany().HasForeignKey(x => x.WorkflowId).OnDelete(DeleteBehavior.Restrict); });
    }
}
