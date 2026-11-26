using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationHub.Infrastructure.Workflows;

[DbContext(typeof(WorkflowDbContext))]
public sealed class WorkflowModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => WorkflowModelV1.Build(modelBuilder);
}

// Frozen migration target: future snapshots may move to V2; this V1 builder must remain unchanged.
internal static class WorkflowModelV1
{
    public static void Build(ModelBuilder b)
    {
        b.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(b);
        b.Entity("IntegrationHub.Domain.WorkflowDefinitionRecord", e =>
        {
            e.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("character varying(100)");
            e.Property<int>("Version").HasColumnType("integer");
            e.Property<string>("GraphJson").IsRequired().HasColumnType("text");
            e.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            e.HasKey("Id");
            e.HasIndex("Name", "Version").IsUnique();
            e.ToTable("WorkflowDefinitions");
        });
        b.Entity("IntegrationHub.Domain.WorkflowExecutionRecord", e =>
        {
            e.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<Guid>("WorkflowId").HasColumnType("uuid");
            e.Property<string>("Actor").IsRequired().HasMaxLength(100).HasColumnType("character varying(100)");
            e.Property<string>("Status").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)");
            e.Property<DateTimeOffset>("StartedAt").HasColumnType("timestamp with time zone");
            e.Property<long>("DurationMs").HasColumnType("bigint");
            e.Property<string>("Output").HasColumnType("text");
            e.Property<string>("ResultsJson").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("WorkflowId", "StartedAt");
            e.ToTable("WorkflowExecutions");
        });
        b.Entity("IntegrationHub.Domain.WorkflowExecutionRecord", e => e.HasOne("IntegrationHub.Domain.WorkflowDefinitionRecord", null).WithMany().HasForeignKey("WorkflowId").OnDelete(DeleteBehavior.Restrict).IsRequired());
    }
}
