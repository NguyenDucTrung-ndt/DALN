using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckLink.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShipmentDistance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedDistanceKm",
                table: "Shipments",
                type: "decimal(8,1)",
                precision: 8,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EstimatedDurationMinutes",
                table: "Shipments",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_EstimatedDistanceKm",
                table: "Shipments",
                sql: "[EstimatedDistanceKm] IS NULL OR [EstimatedDistanceKm] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_EstimatedDurationMinutes",
                table: "Shipments",
                sql: "[EstimatedDurationMinutes] IS NULL OR [EstimatedDurationMinutes] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_EstimatedDistanceKm",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_EstimatedDurationMinutes",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EstimatedDistanceKm",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EstimatedDurationMinutes",
                table: "Shipments");
        }
    }
}
