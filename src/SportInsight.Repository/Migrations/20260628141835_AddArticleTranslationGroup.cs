using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportInsight.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddArticleTranslationGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TranslationGroupId",
                table: "Articles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Articles_TranslationGroupId",
                table: "Articles",
                column: "TranslationGroupId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Articles_TranslationGroupId",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "TranslationGroupId",
                table: "Articles");
        }
    }
}
