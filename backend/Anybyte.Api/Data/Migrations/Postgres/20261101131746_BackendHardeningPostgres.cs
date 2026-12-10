using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Anybyte.Api.Data.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class BackendHardeningPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Audits_ProjectId",
                table: "Audits");

            migrationBuilder.AddColumn<bool>(
                name: "RegistrationPending",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ModerationHidden",
                table: "Projects",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SearchText",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "Version",
                table: "Projects",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "FileDeletions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    Path = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileDeletions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTags",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectTags", x => new { x.ProjectId, x.Kind, x.Value });
                    table.ForeignKey(
                        name: "FK_ProjectTags_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectViews",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ViewerHash = table.Column<string>(type: "text", nullable: false),
                    SeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectViews", x => new { x.ProjectId, x.ViewerHash });
                    table.ForeignKey(
                        name: "FK_ProjectViews_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                UPDATE "Audits" SET "Status" = 'failed', "Error" = 'Дубликат задания закрыт при обновлении схемы.'
                WHERE "Id" IN (SELECT "Id" FROM (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "ProjectId" ORDER BY "CreatedAt", "Id") AS rank
                    FROM "Audits" WHERE "Status" IN ('queued', 'running')
                ) AS duplicate_runs WHERE rank > 1);
                UPDATE "Projects" SET "ModerationHidden" = TRUE
                WHERE "Withdrawn" = TRUE AND "ReviewReason" IS NOT NULL;
                """);

            migrationBuilder.Sql("""
                CREATE INDEX "IX_Projects_Search" ON "Projects" USING GIN
                ((setweight(to_tsvector('simple', "Title"), 'A') || setweight(to_tsvector('simple', "Tagline"), 'B') || to_tsvector('simple', "Description")));
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Audits_ProjectId",
                table: "Audits",
                column: "ProjectId",
                unique: true,
                filter: "\"Status\" IN ('queued', 'running')");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTags_Kind_Value_ProjectId",
                table: "ProjectTags",
                columns: new[] { "Kind", "Value", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectViews_SeenAt",
                table: "ProjectViews",
                column: "SeenAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_Projects_Search" """);
            migrationBuilder.DropTable(
                name: "FileDeletions");

            migrationBuilder.DropTable(
                name: "ProjectTags");

            migrationBuilder.DropTable(
                name: "ProjectViews");

            migrationBuilder.DropIndex(
                name: "IX_Audits_ProjectId",
                table: "Audits");

            migrationBuilder.DropColumn(
                name: "RegistrationPending",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ModerationHidden",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchText",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Projects");

            migrationBuilder.CreateIndex(
                name: "IX_Audits_ProjectId",
                table: "Audits",
                column: "ProjectId");
        }
    }
}
