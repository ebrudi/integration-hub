using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationHub.Infrastructure.Migrations;
[DbContext(typeof(HubDbContext))]
[Migration("202611260001_Initial")]
public sealed class Initial : Migration
{
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder b)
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

    protected override void Up(MigrationBuilder m) => m.Sql("""
 CREATE TABLE "Messages" ("Id" uuid PRIMARY KEY,"CorrelationId" text NOT NULL,"Source" text NOT NULL,"Target" text NOT NULL,"SourceFormat" text NOT NULL,"TargetFormat" text NOT NULL,"Status" text NOT NULL,"CreatedAt" timestamptz NOT NULL,"DurationMs" bigint NOT NULL,"Attempts" integer NOT NULL,"Error" text NULL,"Payload" text NOT NULL,"Output" text NULL,"IdempotencyKey" text NOT NULL,"MappingId" uuid NULL,"SendToErp" boolean NOT NULL,"NextAttemptAt" timestamptz NULL);
 CREATE UNIQUE INDEX "IX_Messages_IdempotencyKey" ON "Messages"("IdempotencyKey");
 CREATE INDEX "IX_Messages_Status_CreatedAt" ON "Messages"("Status","CreatedAt");
 CREATE TABLE "MessageEvents" ("Id" bigint GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,"MessageId" uuid NOT NULL REFERENCES "Messages"("Id") ON DELETE CASCADE,"At" timestamptz NOT NULL,"Status" text NOT NULL,"Detail" text NOT NULL);
 CREATE INDEX "IX_MessageEvents_MessageId" ON "MessageEvents"("MessageId");
 CREATE TABLE "Mappings" ("Id" uuid PRIMARY KEY,"Name" text NOT NULL,"Version" integer NOT NULL,"RulesJson" text NOT NULL,"CreatedAt" timestamptz NOT NULL);
 CREATE UNIQUE INDEX "IX_Mappings_Name_Version" ON "Mappings"("Name","Version");
 CREATE TABLE "Partners" ("Id" uuid PRIMARY KEY,"Code" text NOT NULL,"Name" text NOT NULL,"Email" text NOT NULL,"IsActive" boolean NOT NULL,"MessageTypes" text NOT NULL);
 CREATE UNIQUE INDEX "IX_Partners_Code" ON "Partners"("Code");
 CREATE TABLE "Users" ("Id" uuid PRIMARY KEY,"Username" text NOT NULL,"PasswordHash" text NOT NULL,"Role" text NOT NULL);
 CREATE UNIQUE INDEX "IX_Users_Username" ON "Users"("Username");
 CREATE TABLE "Audit" ("Id" bigint GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,"At" timestamptz NOT NULL,"Actor" text NOT NULL,"Action" text NOT NULL,"Resource" text NOT NULL);
 """);
    protected override void Down(MigrationBuilder m) => m.Sql("DROP TABLE \"MessageEvents\",\"Messages\",\"Mappings\",\"Partners\",\"Users\",\"Audit\";");
}

