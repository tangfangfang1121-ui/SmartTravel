using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPhotoUrlToFavoriteLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoUrl",
                table: "FavoriteLocations",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoUrl",
                table: "FavoriteLocations");
        }
    }
}
