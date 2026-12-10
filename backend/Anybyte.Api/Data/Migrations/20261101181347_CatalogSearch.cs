using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Anybyte.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CatalogSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchLexemes",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchSummaryLexemes",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTechnologies",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTechnologyLexemes",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTitle",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTitleLexemes",
                table: "Projects",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SearchVersion",
                table: "Projects",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SearchLexemes",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchSummaryLexemes",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchTechnologies",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchTechnologyLexemes",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchTitle",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchTitleLexemes",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SearchVersion",
                table: "Projects");
        }
    }
}
