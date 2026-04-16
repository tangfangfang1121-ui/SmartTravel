using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFolderToFavorites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FavoriteLocations_UserId_PlaceId",
                table: "FavoriteLocations");

            migrationBuilder.AddColumn<string>(
                name: "FolderName",
                table: "FavoriteLocations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_FavoriteLocations_UserId_PlaceId_FolderName",
                table: "FavoriteLocations",
                columns: new[] { "UserId", "PlaceId", "FolderName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FavoriteLocations_UserId_PlaceId_FolderName",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "FolderName",
                table: "FavoriteLocations");

            migrationBuilder.CreateIndex(
                name: "IX_FavoriteLocations_UserId_PlaceId",
                table: "FavoriteLocations",
                columns: new[] { "UserId", "PlaceId" },
                unique: true);
        }
    }
}
