using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFavoriteFoldersTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FavoriteFolderId",
                table: "FavoriteLocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FavoriteFolders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FavoriteFolders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FavoriteLocations_FavoriteFolderId",
                table: "FavoriteLocations",
                column: "FavoriteFolderId");

            migrationBuilder.AddForeignKey(
                name: "FK_FavoriteLocations_FavoriteFolders_FavoriteFolderId",
                table: "FavoriteLocations",
                column: "FavoriteFolderId",
                principalTable: "FavoriteFolders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Backfill existing folders
            migrationBuilder.Sql(@"
                INSERT INTO ""FavoriteFolders"" (""Id"", ""UserId"", ""Name"", ""CreatedAt"")
                SELECT gen_random_uuid(), ""UserId"", ""FolderName"", NOW()
                FROM ""FavoriteLocations""
                GROUP BY ""UserId"", ""FolderName""
                ON CONFLICT DO NOTHING;
            ");

            // Link existing locations to folders
            migrationBuilder.Sql(@"
                UPDATE ""FavoriteLocations"" AS l
                SET ""FavoriteFolderId"" = f.""Id""
                FROM ""FavoriteFolders"" AS f
                WHERE l.""UserId"" = f.""UserId"" AND l.""FolderName"" = f.""Name"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FavoriteLocations_FavoriteFolders_FavoriteFolderId",
                table: "FavoriteLocations");

            migrationBuilder.DropTable(
                name: "FavoriteFolders");

            migrationBuilder.DropIndex(
                name: "IX_FavoriteLocations_FavoriteFolderId",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "FavoriteFolderId",
                table: "FavoriteLocations");
        }
    }
}
