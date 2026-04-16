using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartTravel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "CloseTime",
                table: "FavoriteLocations",
                type: "interval",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "OpenTime",
                table: "FavoriteLocations",
                type: "interval",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<double>(
                name: "Rating",
                table: "FavoriteLocations",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresBooking",
                table: "FavoriteLocations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresTicket",
                table: "FavoriteLocations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "StayMinutes",
                table: "FavoriteLocations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "FavoriteLocations",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CloseTime",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "OpenTime",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "RequiresBooking",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "RequiresTicket",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "StayMinutes",
                table: "FavoriteLocations");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "FavoriteLocations");
        }
    }
}
