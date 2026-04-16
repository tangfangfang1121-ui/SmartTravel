using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTableAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FavoriteLocations_FavoriteFolders_FavoriteFolderId",
                table: "FavoriteLocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FavoriteLocations",
                table: "FavoriteLocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FavoriteFolders",
                table: "FavoriteFolders");

            migrationBuilder.RenameTable(
                name: "FavoriteLocations",
                newName: "favoritelocations");

            migrationBuilder.RenameTable(
                name: "FavoriteFolders",
                newName: "favoritefolders");

            migrationBuilder.RenameIndex(
                name: "IX_FavoriteLocations_UserId_PlaceId_FolderName",
                table: "favoritelocations",
                newName: "IX_favoritelocations_UserId_PlaceId_FolderName");

            migrationBuilder.RenameIndex(
                name: "IX_FavoriteLocations_FavoriteFolderId",
                table: "favoritelocations",
                newName: "IX_favoritelocations_FavoriteFolderId");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "favoritefolders",
                newName: "userid");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "favoritefolders",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "favoritefolders",
                newName: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_favoritelocations",
                table: "favoritelocations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_favoritefolders",
                table: "favoritefolders",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_favoritelocations_favoritefolders_FavoriteFolderId",
                table: "favoritelocations",
                column: "FavoriteFolderId",
                principalTable: "favoritefolders",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_favoritelocations_favoritefolders_FavoriteFolderId",
                table: "favoritelocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_favoritelocations",
                table: "favoritelocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_favoritefolders",
                table: "favoritefolders");

            migrationBuilder.RenameTable(
                name: "favoritelocations",
                newName: "FavoriteLocations");

            migrationBuilder.RenameTable(
                name: "favoritefolders",
                newName: "FavoriteFolders");

            migrationBuilder.RenameIndex(
                name: "IX_favoritelocations_UserId_PlaceId_FolderName",
                table: "FavoriteLocations",
                newName: "IX_FavoriteLocations_UserId_PlaceId_FolderName");

            migrationBuilder.RenameIndex(
                name: "IX_favoritelocations_FavoriteFolderId",
                table: "FavoriteLocations",
                newName: "IX_FavoriteLocations_FavoriteFolderId");

            migrationBuilder.RenameColumn(
                name: "userid",
                table: "FavoriteFolders",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "FavoriteFolders",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "FavoriteFolders",
                newName: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FavoriteLocations",
                table: "FavoriteLocations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FavoriteFolders",
                table: "FavoriteFolders",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FavoriteLocations_FavoriteFolders_FavoriteFolderId",
                table: "FavoriteLocations",
                column: "FavoriteFolderId",
                principalTable: "FavoriteFolders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
