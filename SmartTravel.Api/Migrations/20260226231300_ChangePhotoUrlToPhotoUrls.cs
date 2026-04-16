using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class ChangePhotoUrlToPhotoUrls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoUrl",
                table: "FavoriteLocations");

            migrationBuilder.AddColumn<List<string>>(
                name: "PhotoUrls",
                table: "FavoriteLocations",
                type: "text[]",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoUrls",
                table: "FavoriteLocations");

            migrationBuilder.AddColumn<string>(
                name: "PhotoUrl",
                table: "FavoriteLocations",
                type: "text",
                nullable: true);
        }
    }
}
