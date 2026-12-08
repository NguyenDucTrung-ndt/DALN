using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckLink.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShipmentCoordinates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryLatitude",
                table: "Shipments",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryLongitude",
                table: "Shipments",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PickupLatitude",
                table: "Shipments",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PickupLongitude",
                table: "Shipments",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_DeliveryCoordsPair",
                table: "Shipments",
                sql: "([DeliveryLatitude] IS NULL AND [DeliveryLongitude] IS NULL) OR ([DeliveryLatitude] IS NOT NULL AND [DeliveryLongitude] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_DeliveryLat",
                table: "Shipments",
                sql: "[DeliveryLatitude] IS NULL OR ([DeliveryLatitude] >= -90 AND [DeliveryLatitude] <= 90)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_DeliveryLng",
                table: "Shipments",
                sql: "[DeliveryLongitude] IS NULL OR ([DeliveryLongitude] >= -180 AND [DeliveryLongitude] <= 180)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_PickupCoordsPair",
                table: "Shipments",
                sql: "([PickupLatitude] IS NULL AND [PickupLongitude] IS NULL) OR ([PickupLatitude] IS NOT NULL AND [PickupLongitude] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_PickupLat",
                table: "Shipments",
                sql: "[PickupLatitude] IS NULL OR ([PickupLatitude] >= -90 AND [PickupLatitude] <= 90)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Shipments_PickupLng",
                table: "Shipments",
                sql: "[PickupLongitude] IS NULL OR ([PickupLongitude] >= -180 AND [PickupLongitude] <= 180)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_DeliveryCoordsPair",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_DeliveryLat",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_DeliveryLng",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_PickupCoordsPair",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_PickupLat",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Shipments_PickupLng",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "DeliveryLatitude",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "DeliveryLongitude",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PickupLatitude",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PickupLongitude",
                table: "Shipments");
        }
    }
}
