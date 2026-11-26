using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
namespace IntegrationHub.Infrastructure.Migrations;
[DbContext(typeof(HubDbContext))]
[Migration("202611260003_Administration")]
public sealed class Administration : Migration
{
    protected override void BuildTargetModel(ModelBuilder b)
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
            e.Property<System.Boolean>("AsyncProcessing").IsRequired().HasColumnType("boolean");
            e.Property<System.Int32>("DispatchGeneration").IsRequired().HasColumnType("integer");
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
            e.Property<Guid?>("MappingId").HasColumnType("uuid");
            e.Property<Guid?>("WorkflowId").HasColumnType("uuid");
            e.Property<string>("ConnectionProfile").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("character varying(100)").HasDefaultValue("local-erp-orders");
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
            e.Property<bool>("IsActive").ValueGeneratedOnAdd().HasColumnType("boolean").HasDefaultValue(true);
            e.Property<bool>("IsDevelopmentDemo").HasColumnType("boolean");
            e.Property<int>("SecurityVersion").HasColumnType("integer");
            e.Property<System.Guid>("Id").IsRequired().ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<System.String>("PasswordHash").IsRequired().HasColumnType("text");
            e.Property<System.String>("Role").IsRequired().HasColumnType("text");
            e.Property<System.String>("Username").IsRequired().HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("Username").IsUnique();
            e.ToTable("Users");
        });
        b.Entity("IntegrationHub.Domain.OutboxMessage", e =>
        {
            e.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            e.Property<Guid>("MessageId").HasColumnType("uuid");
            e.Property<int>("Generation").HasColumnType("integer");
            e.Property<int>("Attempt").HasColumnType("integer");
            e.Property<string>("Destination").IsRequired().HasColumnType("text");
            e.Property<string>("CorrelationId").IsRequired().HasColumnType("text");
            e.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("PublishedAt").HasColumnType("timestamp with time zone");
            e.Property<int>("PublishAttempts").HasColumnType("integer");
            e.Property<string>("LastError").HasColumnType("text");
            e.HasKey("Id");
            e.HasIndex("PublishedAt");
            e.HasIndex("MessageId", "Generation", "Attempt", "Destination").IsUnique();
            e.ToTable("Outbox");
        });
        b.Entity("IntegrationHub.Domain.OutboxMessage", e => e.HasOne("IntegrationHub.Domain.Message", null).WithMany().HasForeignKey("MessageId").OnDelete(DeleteBehavior.Restrict).IsRequired());
        b.Entity("IntegrationHub.Domain.MessageEvent", e => e.HasOne("IntegrationHub.Domain.Message", null).WithMany("History").HasForeignKey("MessageId").OnDelete(DeleteBehavior.Cascade).IsRequired());
        b.Entity("IntegrationHub.Domain.Message", e => e.Navigation("History"));
    }
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<Guid>(name: "MappingId", table: "Partners", type: "uuid", nullable: true);
        m.AddColumn<Guid>(name: "WorkflowId", table: "Partners", type: "uuid", nullable: true);
        m.AddColumn<string>(name: "ConnectionProfile", table: "Partners", type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "local-erp-orders");
        m.AddColumn<bool>(name: "IsActive", table: "Users", type: "boolean", nullable: false, defaultValue: true);
        m.AddColumn<bool>(name: "IsDevelopmentDemo", table: "Users", type: "boolean", nullable: false, defaultValue: false);
        m.AddColumn<int>(name: "SecurityVersion", table: "Users", type: "integer", nullable: false, defaultValue: 0);
        m.Sql("UPDATE \"Users\" SET \"IsDevelopmentDemo\"=TRUE WHERE \"Username\" IN ('admin','developer','operator','viewer')");
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("MappingId", "Partners");
        m.DropColumn("WorkflowId", "Partners");
        m.DropColumn("ConnectionProfile", "Partners");
        m.DropColumn("IsActive", "Users");
        m.DropColumn("IsDevelopmentDemo", "Users");
        m.DropColumn("SecurityVersion", "Users");
    }
}
