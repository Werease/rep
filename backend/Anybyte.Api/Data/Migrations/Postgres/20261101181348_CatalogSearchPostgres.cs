using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Anybyte.Api.Data.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class CatalogSearchPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchLexemes",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchSummaryLexemes",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTechnologies",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTechnologyLexemes",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTitle",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTitleLexemes",
                table: "Projects",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SearchVersion",
                table: "Projects",
                type: "integer",
                nullable: false,
                defaultValue: 0);
            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS pg_trgm;
                CREATE EXTENSION IF NOT EXISTS fuzzystrmatch;
                DROP INDEX "IX_Projects_Search";
                CREATE INDEX "IX_Projects_Search" ON "Projects" USING GIN (to_tsvector('simple', "SearchLexemes"));
                CREATE INDEX "IX_Projects_SearchTitleTrigrams" ON "Projects" USING GIN ("SearchTitle" gin_trgm_ops);
                CREATE INDEX "IX_Projects_SearchTechnologyTrigrams" ON "Projects" USING GIN ("SearchTechnologies" gin_trgm_ops);
                CREATE FUNCTION anybyte_typo_match(needle text, haystack text) RETURNS boolean
                LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE AS $function$
                    SELECT CASE WHEN char_length(needle) BETWEEN 4 AND 64 THEN EXISTS (
                        SELECT 1 FROM unnest(string_to_array(haystack, ' ')) AS words(word)
                        WHERE char_length(word) BETWEEN 1 AND 64
                        AND abs(char_length(word) - char_length(needle)) <= CASE WHEN char_length(needle) >= 5 THEN 2 ELSE 1 END
                        AND levenshtein_less_equal(left(needle, 64), left(word, 64), CASE WHEN char_length(needle) >= 5 THEN 2 ELSE 1 END)
                            <= CASE WHEN char_length(needle) >= 5 THEN 2 ELSE 1 END
                    ) ELSE false END;
                $function$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Extensions may be shared by other features; leave them installed on rollback.
            migrationBuilder.Sql("""
                DROP FUNCTION anybyte_typo_match(text, text);
                DROP INDEX "IX_Projects_Search";
                DROP INDEX "IX_Projects_SearchTitleTrigrams";
                DROP INDEX "IX_Projects_SearchTechnologyTrigrams";
                CREATE INDEX "IX_Projects_Search" ON "Projects" USING GIN
                ((setweight(to_tsvector('simple', "Title"), 'A') || setweight(to_tsvector('simple', "Tagline"), 'B') || to_tsvector('simple', "Description")));
                """);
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
