using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportInsight.Repository.Migrations
{
    /// <inheritdoc />
    public partial class MediaStorageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Url",
                table: "MediaFiles",
                newName: "StorageKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StorageKey",
                table: "MediaFiles",
                newName: "Url");
        }
    }
}
