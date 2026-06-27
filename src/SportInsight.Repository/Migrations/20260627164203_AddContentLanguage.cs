using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportInsight.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddContentLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tags_Slug",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Categories_Slug",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Articles_Slug",
                table: "Articles");

            migrationBuilder.AddColumn<string>(
                name: "Language",
                table: "Tags",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en");

            migrationBuilder.AddColumn<string>(
                name: "Language",
                table: "Categories",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en");

            migrationBuilder.AddColumn<string>(
                name: "Language",
                table: "Articles",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_Slug_Language",
                table: "Tags",
                columns: new[] { "Slug", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Slug_Language",
                table: "Categories",
                columns: new[] { "Slug", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Articles_Slug_Language",
                table: "Articles",
                columns: new[] { "Slug", "Language" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tags_Slug_Language",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Categories_Slug_Language",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Articles_Slug_Language",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "Language",
                table: "Tags");

            migrationBuilder.DropColumn(
                name: "Language",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "Language",
                table: "Articles");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_Slug",
                table: "Tags",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Slug",
                table: "Categories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Articles_Slug",
                table: "Articles",
                column: "Slug",
                unique: true);
        }
    }
}
