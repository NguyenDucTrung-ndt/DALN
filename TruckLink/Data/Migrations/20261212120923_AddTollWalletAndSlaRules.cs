using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckLink.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTollWalletAndSlaRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "ApprovalStatus",
                table: "TripExpenses",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "TripExpenses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByUserId",
                table: "TripExpenses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "TripExpenses",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "TripExpenses",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<bool>(
                name: "WalletCredited",
                table: "TripExpenses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveredAt",
                table: "Shipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyBonusPercent",
                table: "Shipments",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyDeliveryBonus",
                table: "Shipments",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "EarlyHours",
                table: "Shipments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyInvoiceDiscount",
                table: "Shipments",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LateDeliveryPenalty",
                table: "Shipments",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "LateHours",
                table: "Shipments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PenaltyReviewedAt",
                table: "Shipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PenaltyReviewedByUserId",
                table: "Shipments",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "PenaltyWaiveCategory",
                table: "Shipments",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PenaltyWaiveReason",
                table: "Shipments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PenaltyWaived",
                table: "Shipments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SlaDiffMinutes",
                table: "Shipments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte>(
                name: "SlaStatus",
                table: "Shipments",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyBonusMaxPercent",
                table: "PricingRules",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 15.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyBonusPercentPerHour",
                table: "PricingRules",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 1.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "LatePenaltyPerHour",
                table: "PricingRules",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 30000m);

            migrationBuilder.AddColumn<int>(
                name: "LateReviewThresholdHours",
                table: "PricingRules",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseFreightAmount",
                table: "Invoices",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyDiscountAmount",
                table: "Invoices",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Drivers",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "WalletBalance",
                table: "Drivers",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "DriverWalletTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverId = table.Column<int>(type: "int", nullable: false),
                    ShipmentId = table.Column<int>(type: "int", nullable: true),
                    TripExpenseId = table.Column<int>(type: "int", nullable: true),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    BalanceBefore = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverWalletTransactions", x => x.Id);
                    table.CheckConstraint("CK_DriverWalletTransactions_Amount", "[Amount] <> 0");
                    table.CheckConstraint("CK_DriverWalletTransactions_Balances", "[BalanceBefore] >= 0 AND [BalanceAfter] >= 0");
                    table.ForeignKey(
                        name: "FK_DriverWalletTransactions_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DriverWalletTransactions_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DriverWalletTransactions_Shipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DriverWalletTransactions_TripExpenses_TripExpenseId",
                        column: x => x.TripExpenseId,
                        principalTable: "TripExpenses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.UpdateData(
                table: "PricingRules",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "EarlyBonusMaxPercent", "EarlyBonusPercentPerHour", "LatePenaltyPerHour", "LateReviewThresholdHours" },
                values: new object[] { 15.00m, 1.00m, 30000m, 3 });

            migrationBuilder.CreateIndex(
                name: "IX_TripExpenses_ApprovalStatus_Category",
                table: "TripExpenses",
                columns: new[] { "ApprovalStatus", "Category" });

            migrationBuilder.CreateIndex(
                name: "IX_TripExpenses_ApprovedByUserId",
                table: "TripExpenses",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_PenaltyReviewedByUserId",
                table: "Shipments",
                column: "PenaltyReviewedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PricingRules_Sla",
                table: "PricingRules",
                sql: "[EarlyBonusPercentPerHour] >= 0 AND [EarlyBonusMaxPercent] >= 0 AND [LateReviewThresholdHours] >= 0 AND [LatePenaltyPerHour] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Drivers_WalletBalance",
                table: "Drivers",
                sql: "[WalletBalance] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_DriverWalletTransactions_CreatedByUserId",
                table: "DriverWalletTransactions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverWalletTransactions_DriverId_CreatedAt",
                table: "DriverWalletTransactions",
                columns: new[] { "DriverId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverWalletTransactions_ShipmentId",
                table: "DriverWalletTransactions",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "UX_DriverWalletTransactions_TripExpenseId",
                table: "DriverWalletTransactions",
                column: "TripExpenseId",
                unique: true,
                filter: "[TripExpenseId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Shipments_AspNetUsers_PenaltyReviewedByUserId",
                table: "Shipments",
                column: "PenaltyReviewedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TripExpenses_AspNetUsers_ApprovedByUserId",
                table: "TripExpenses",
                column: "ApprovedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("UPDATE Invoices SET BaseFreightAmount = Amount WHERE BaseFreightAmount = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Shipments_AspNetUsers_PenaltyReviewedByUserId",
                table: "Shipments");

            migrationBuilder.DropForeignKey(
                name: "FK_TripExpenses_AspNetUsers_ApprovedByUserId",
                table: "TripExpenses");

            migrationBuilder.DropTable(
                name: "DriverWalletTransactions");

            migrationBuilder.DropIndex(
                name: "IX_TripExpenses_ApprovalStatus_Category",
                table: "TripExpenses");

            migrationBuilder.DropIndex(
                name: "IX_TripExpenses_ApprovedByUserId",
                table: "TripExpenses");

            migrationBuilder.DropIndex(
                name: "IX_Shipments_PenaltyReviewedByUserId",
                table: "Shipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PricingRules_Sla",
                table: "PricingRules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Drivers_WalletBalance",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "WalletCredited",
                table: "TripExpenses");

            migrationBuilder.DropColumn(
                name: "DeliveredAt",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EarlyBonusPercent",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EarlyDeliveryBonus",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EarlyHours",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EarlyInvoiceDiscount",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "LateDeliveryPenalty",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "LateHours",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PenaltyReviewedAt",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PenaltyReviewedByUserId",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PenaltyWaiveCategory",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PenaltyWaiveReason",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PenaltyWaived",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "SlaDiffMinutes",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "SlaStatus",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "EarlyBonusMaxPercent",
                table: "PricingRules");

            migrationBuilder.DropColumn(
                name: "EarlyBonusPercentPerHour",
                table: "PricingRules");

            migrationBuilder.DropColumn(
                name: "LatePenaltyPerHour",
                table: "PricingRules");

            migrationBuilder.DropColumn(
                name: "LateReviewThresholdHours",
                table: "PricingRules");

            migrationBuilder.DropColumn(
                name: "BaseFreightAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "EarlyDiscountAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "WalletBalance",
                table: "Drivers");
        }
    }
}
