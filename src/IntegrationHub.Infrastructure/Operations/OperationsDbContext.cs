using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationHub.Infrastructure.Operations;

public sealed class OperationsDbContext(DbContextOptions<OperationsDbContext> options) : DbContext(options)
{
    public DbSet<SchemaRecord> Schemas => Set<SchemaRecord>();
    public DbSet<ScheduleRecord> Schedules => Set<ScheduleRecord>();
    public DbSet<ScheduleRunRecord> Runs => Set<ScheduleRunRecord>();
    public DbSet<RetentionSettingsRecord> Retention => Set<RetentionSettingsRecord>();
    protected override void OnModelCreating(ModelBuilder b) => OperationsModelV1.Build(b);
}
internal static class OperationsModelV1
{
    public static void Build(ModelBuilder b)
    {
        b.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(b);
        b.Entity<RetentionSettingsRecord>(e => { e.ToTable("RetentionSettings"); e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedNever().HasColumnType("integer"); e.Property(x => x.RetentionDays).HasColumnType("integer"); });
        b.Entity<SchemaRecord>(e => { e.ToTable("SchemaVersions"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.Kind).HasMaxLength(16).IsRequired(); e.Property(x => x.Definition).IsRequired(); e.HasIndex(x => new { x.Name, x.Version }).IsUnique(); });
        b.Entity<ScheduleRecord>(e => { e.ToTable("Schedules"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.Kind).HasMaxLength(16).IsRequired(); e.Property(x => x.Expression).HasMaxLength(100).IsRequired(); e.Property(x => x.Timezone).HasMaxLength(100).IsRequired(); e.Property(x => x.Payload).IsRequired(); e.Property(x => x.SourceFormat).HasMaxLength(16).IsRequired(); e.Property(x => x.LastStatus).HasMaxLength(32).IsRequired(); e.HasIndex(x => new { x.IsEnabled, x.NextRunAt }); });
        b.Entity<ScheduleRunRecord>(e => { e.ToTable("ScheduleRuns"); e.HasKey(x => x.Id); e.Property(x => x.Status).HasMaxLength(32).IsRequired(); e.Property(x => x.Error).HasMaxLength(300); e.HasIndex(x => new { x.ScheduleId, x.StartedAt }); e.HasOne<ScheduleRecord>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.Restrict); });
        var schema = b.Entity<SchemaRecord>(); schema.Property(x => x.Id).ValueGeneratedOnAdd().HasColumnType("uuid"); schema.Property(x => x.Version).HasColumnType("integer"); schema.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone"); schema.Property(x => x.MappingId).HasColumnType("uuid"); schema.Property(x => x.WorkflowId).HasColumnType("uuid");
        schema.Property(x => x.Name).HasColumnType("character varying(100)"); schema.Property(x => x.Kind).HasColumnType("character varying(16)"); schema.Property(x => x.Definition).HasColumnType("text");
        var schedule = b.Entity<ScheduleRecord>(); schedule.Property(x => x.Id).ValueGeneratedOnAdd().HasColumnType("uuid"); schedule.Property(x => x.WorkflowId).HasColumnType("uuid"); schedule.Property(x => x.IsEnabled).HasColumnType("boolean");
        schedule.Property(x => x.NextRunAt).HasColumnType("timestamp with time zone"); schedule.Property(x => x.LastRunAt).HasColumnType("timestamp with time zone"); schedule.Property(x => x.LeaseUntil).HasColumnType("timestamp with time zone");
        foreach (var name in new[] { "Name", "Expression", "Timezone" }) schedule.Property<string>(name).HasColumnType("character varying(100)");
        foreach (var name in new[] { "Kind", "SourceFormat" }) schedule.Property<string>(name).HasColumnType("character varying(16)");
        schedule.Property(x => x.Payload).HasColumnType("text"); schedule.Property(x => x.LastStatus).HasColumnType("character varying(32)");
        var run = b.Entity<ScheduleRunRecord>(); run.Property(x => x.Id).ValueGeneratedOnAdd().HasColumnType("uuid"); run.Property(x => x.ScheduleId).HasColumnType("uuid"); run.Property(x => x.ExecutionId).HasColumnType("uuid"); run.Property(x => x.StartedAt).HasColumnType("timestamp with time zone"); run.Property(x => x.DurationMs).HasColumnType("bigint"); run.Property(x => x.Status).HasColumnType("character varying(32)"); run.Property(x => x.Error).HasColumnType("character varying(300)");
    }
}
[DbContext(typeof(OperationsDbContext))]
public sealed class OperationsModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder b) => OperationsModelV1.Build(b);
}
[DbContext(typeof(OperationsDbContext))]
[Migration("202611260301_Operations")]
public sealed class OperationsMigration : Migration
{
    protected override void BuildTargetModel(ModelBuilder b) => OperationsModelV1.Build(b);
    protected override void Up(MigrationBuilder b) => b.Sql("""
        CREATE TABLE "SchemaVersions"("Id" uuid PRIMARY KEY,"Name" varchar(100) NOT NULL,"Kind" varchar(16) NOT NULL,"Version" integer NOT NULL,"Definition" text NOT NULL CHECK(char_length("Definition")<=64000),"MappingId" uuid NULL,"WorkflowId" uuid NULL,"CreatedAt" timestamptz NOT NULL);
        CREATE UNIQUE INDEX "IX_SchemaVersions_Name_Version" ON "SchemaVersions"("Name","Version");
        CREATE TABLE "Schedules"("Id" uuid PRIMARY KEY,"Name" varchar(100) NOT NULL,"WorkflowId" uuid NOT NULL,"Kind" varchar(16) NOT NULL,"Expression" varchar(100) NOT NULL,"Timezone" varchar(100) NOT NULL,"IsEnabled" boolean NOT NULL,"Payload" text NOT NULL CHECK(char_length("Payload")<=1000000),"SourceFormat" varchar(16) NOT NULL,"NextRunAt" timestamptz NOT NULL,"LastRunAt" timestamptz NULL,"LeaseUntil" timestamptz NULL,"LastStatus" varchar(32) NOT NULL);
        CREATE INDEX "IX_Schedules_IsEnabled_NextRunAt" ON "Schedules"("IsEnabled","NextRunAt");
        CREATE TABLE "ScheduleRuns"("Id" uuid PRIMARY KEY,"ScheduleId" uuid NOT NULL REFERENCES "Schedules"("Id") ON DELETE RESTRICT,"ExecutionId" uuid NULL,"Status" varchar(32) NOT NULL,"StartedAt" timestamptz NOT NULL,"DurationMs" bigint NOT NULL,"Error" varchar(300) NULL);
        CREATE INDEX "IX_ScheduleRuns_ScheduleId_StartedAt" ON "ScheduleRuns"("ScheduleId","StartedAt");
        CREATE TABLE "RetentionSettings"("Id" integer PRIMARY KEY CHECK("Id"=1),"RetentionDays" integer NOT NULL CHECK("RetentionDays" BETWEEN 7 AND 3650));
        INSERT INTO "RetentionSettings" VALUES (1,30);
        """);
    protected override void Down(MigrationBuilder b) => b.Sql("DROP TABLE \"RetentionSettings\", \"ScheduleRuns\", \"Schedules\", \"SchemaVersions\";");
}
