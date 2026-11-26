using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationHub.Infrastructure.Workflows;

[DbContext(typeof(WorkflowDbContext))]
[Migration("202611260101_InitialWorkflow")]
public sealed class InitialWorkflowMigration : Migration
{
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder b) => WorkflowModelV1.Build(b);
    protected override void Up(MigrationBuilder b) => b.Sql("""
        CREATE TABLE "WorkflowDefinitions" (
          "Id" uuid PRIMARY KEY, "Name" varchar(100) NOT NULL, "Version" integer NOT NULL,
          "GraphJson" text NOT NULL CHECK(char_length("GraphJson") <= 1100000), "CreatedAt" timestamptz NOT NULL);
        CREATE UNIQUE INDEX "IX_WorkflowDefinitions_Name_Version" ON "WorkflowDefinitions"("Name","Version");
        CREATE TABLE "WorkflowExecutions" (
          "Id" uuid PRIMARY KEY, "WorkflowId" uuid NOT NULL REFERENCES "WorkflowDefinitions"("Id") ON DELETE RESTRICT,
          "Actor" varchar(100) NOT NULL, "Status" varchar(32) NOT NULL, "StartedAt" timestamptz NOT NULL,
          "DurationMs" bigint NOT NULL, "Output" text NULL CHECK(char_length("Output") <= 2000000),
          "ResultsJson" text NOT NULL CHECK(char_length("ResultsJson") <= 500000));
        CREATE INDEX "IX_WorkflowExecutions_WorkflowId_StartedAt" ON "WorkflowExecutions"("WorkflowId","StartedAt");
        """);
    protected override void Down(MigrationBuilder b) => b.Sql("DROP TABLE \"WorkflowExecutions\", \"WorkflowDefinitions\";");
}
