using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteDataJsonToItinerary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RouteDataJson",
                table: "Itineraries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuitabilityScore",
                table: "Itineraries",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RouteDataJson",
                table: "Itineraries");

            migrationBuilder.DropColumn(
                name: "SuitabilityScore",
                table: "Itineraries");
        }
    }
}
