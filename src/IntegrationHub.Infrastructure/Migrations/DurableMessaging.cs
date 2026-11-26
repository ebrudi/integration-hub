using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
namespace IntegrationHub.Infrastructure.Migrations;
[DbContext(typeof(HubDbContext))]
[Migration("202611260002_DurableMessaging")]
public sealed class DurableMessaging : Migration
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
        m.AddColumn<bool>(name: "AsyncProcessing", table: "Messages", type: "boolean", nullable: false, defaultValue: false);
        m.AddColumn<int>(name: "DispatchGeneration", table: "Messages", type: "integer", nullable: false, defaultValue: 0);
        m.CreateTable(name: "Outbox", columns: t => new
        {
            Id = t.Column<Guid>(type: "uuid", nullable: false),
            MessageId = t.Column<Guid>(type: "uuid", nullable: false),
            Generation = t.Column<int>(type: "integer", nullable: false),
            Attempt = t.Column<int>(type: "integer", nullable: false),
            Destination = t.Column<string>(type: "text", nullable: false),
            CorrelationId = t.Column<string>(type: "text", nullable: false),
            CreatedAt = t.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            PublishedAt = t.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            PublishAttempts = t.Column<int>(type: "integer", nullable: false),
            LastError = t.Column<string>(type: "text", nullable: true)
        }, constraints: t =>
        {
            t.PrimaryKey("PK_Outbox", x => x.Id);
            t.ForeignKey("FK_Outbox_Messages_MessageId", x => x.MessageId, "Messages", "Id", onDelete: ReferentialAction.Restrict);
        });
        m.CreateIndex("IX_Outbox_PublishedAt", "Outbox", "PublishedAt");
        m.CreateIndex("IX_Outbox_MessageId_Generation_Attempt_Destination", "Outbox", new[] { "MessageId", "Generation", "Attempt", "Destination" }, unique: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("Outbox");
        m.DropColumn("AsyncProcessing", "Messages");
        m.DropColumn("DispatchGeneration", "Messages");
    }
}
