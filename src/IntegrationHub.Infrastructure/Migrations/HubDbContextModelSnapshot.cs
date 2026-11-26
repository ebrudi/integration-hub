using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace IntegrationHub.Infrastructure.Migrations;
[DbContext(typeof(HubDbContext))]
public sealed class HubDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder b) => Build(b);
    public static void Build(ModelBuilder b)
    {
        b.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(b);
        b.Entity("IntegrationHub.Domain.AuditEntry", e =>
        {
            e.Property<System.Int64>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("bigint").HasAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
            e.Property<System.String>("Action").IsRequired().HasColumnType("text");
            e.Property<System.String>("Actor").IsRequired().HasColumnType("text");
            e.Property<System.DateTimeOffset>("At").IsRequired().HasColumnType("timestamp with time zone");
            e.Property<System.String>("Resource").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.ToTable("Audit");
        });
        b.Entity("IntegrationHub.Domain.Mapping", e =>
        {
            e.Property<System.Guid>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<System.DateTimeOffset>("CreatedAt").IsRequired().HasColumnType("timestamp with time zone");
            e.Property<System.String>("Name").IsRequired().HasColumnType("text");
            e.Property<System.String>("RulesJson").IsRequired().HasColumnType("text");
            e.Property<System.Int32>("Version").IsRequired().HasColumnType("integer");
            e.HasKey("Id");
            e.HasIndex("Name", "Version").IsUnique();
            e.ToTable("Mappings");
        });
        b.Entity("IntegrationHub.Domain.Message", e =>
        {
            e.Property<System.Guid>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<System.Int32>("Attempts").IsRequired().HasColumnType("integer");
            e.Property<System.String>("CorrelationId").IsRequired().HasColumnType("text");
            e.Property<System.DateTimeOffset>("CreatedAt").IsRequired().HasColumnType("timestamp with time zone");
            e.Property<System.Int64>("DurationMs").IsRequired().HasColumnType("bigint");
            e.Property<System.String>("Error").HasColumnType("text");
            e.Property<System.String>("IdempotencyKey").IsRequired().HasColumnType("text");
            e.Property<System.Guid?>("MappingId").HasColumnType("uuid");
            e.Property<System.DateTimeOffset?>("NextAttemptAt").HasColumnType("timestamp with time zone");
            e.Property<System.String>("Output").HasColumnType("text");
            e.Property<System.String>("Payload").IsRequired().HasColumnType("text");
            e.Property<System.Boolean>("SendToErp").IsRequired().HasColumnType("boolean");
            e.Property<System.String>("Source").IsRequired().HasColumnType("text");
            e.Property<System.String>("SourceFormat").IsRequired().HasColumnType("text");
            e.Property<System.String>("Status").IsRequired().HasColumnType("text");
            e.Property<System.String>("Target").IsRequired().HasColumnType("text");
            e.Property<System.String>("TargetFormat").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("IdempotencyKey").IsUnique();
            e.HasIndex("Status", "CreatedAt");
            e.ToTable("Messages");
        });
        b.Entity("IntegrationHub.Domain.MessageEvent", e =>
        {
            e.Property<System.Int64>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("bigint").HasAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
            e.Property<System.DateTimeOffset>("At").IsRequired().HasColumnType("timestamp with time zone");
            e.Property<System.String>("Detail").IsRequired().HasColumnType("text");
            e.Property<System.Guid>("MessageId").IsRequired().HasColumnType("uuid");
            e.Property<System.String>("Status").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("MessageId");
            e.ToTable("MessageEvents");
        });
        b.Entity("IntegrationHub.Domain.Partner", e =>
        {
            e.Property<System.Guid>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<System.String>("Code").IsRequired().HasColumnType("text");
            e.Property<System.String>("Email").IsRequired().HasColumnType("text");
            e.Property<System.Boolean>("IsActive").IsRequired().HasColumnType("boolean");
            e.Property<System.String>("MessageTypes").IsRequired().HasColumnType("text");
            e.Property<System.String>("Name").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("Code").IsUnique();
            e.ToTable("Partners");
        });
        b.Entity("IntegrationHub.Domain.User", e =>
        {
            e.Property<System.Guid>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<System.String>("PasswordHash").IsRequired().HasColumnType("text");
            e.Property<System.String>("Role").IsRequired().HasColumnType("text");
            e.Property<System.String>("Username").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("Username").IsUnique();
            e.ToTable("Users");
        });
        b.Entity("IntegrationHub.Domain.MessageEvent", e => e.HasOne("IntegrationHub.Domain.Message", null).WithMany("History").HasForeignKey("MessageId").OnDelete(DeleteBehavior.Cascade).IsRequired());
        b.Entity("IntegrationHub.Domain.Message", e => e.Navigation("History"));
    }
}
