using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TruckLink.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConvertToCompanyFleetTms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "DriverId",
                table: "Vehicles",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CurrentOdometerKm",
                table: "Vehicles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "HomeDepot",
                table: "Vehicles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "OperationalStatus",
                table: "Vehicles",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<decimal>(
                name: "FinalPrice",
                table: "Shipments",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "PaymentStatus",
                table: "Shipments",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<decimal>(
                name: "QuotedPrice",
                table: "Shipments",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "AvailabilityStatus",
                table: "Drivers",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<string>(
                name: "BaseDepot",
                table: "Drivers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseSalary",
                table: "Drivers",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeCode",
                table: "Drivers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "HireDate",
                table: "Drivers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TripAllowanceRate",
                table: "Drivers",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "AssignedByUserId",
                table: "Bookings",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DispatchNote",
                table: "Bookings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DriverConfirmedAt",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DriverSettlements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    CompletedTrips = table.Column<int>(type: "int", nullable: false),
                    TotalDistanceKm = table.Column<decimal>(type: "decimal(10,1)", precision: 10, scale: 1, nullable: false),
                    BaseSalary = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    TripAllowanceTotal = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Bonus = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Deduction = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    TotalPayable = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverSettlements", x => x.Id);
                    table.CheckConstraint("CK_DriverSettlements_Period", "[Month] BETWEEN 1 AND 12 AND [Year] BETWEEN 2020 AND 2100");
                    table.ForeignKey(
                        name: "FK_DriverSettlements_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ShipmentId = table.Column<int>(type: "int", nullable: false),
                    ShipperId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.CheckConstraint("CK_Invoices_Amount", "[Amount] > 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [Amount]");
                    table.ForeignKey(
                        name: "FK_Invoices_Shipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoices_Shippers_ShipperId",
                        column: x => x.ShipperId,
                        principalTable: "Shippers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PricingRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    VehicleTypeId = table.Column<int>(type: "int", nullable: false),
                    BodyTypeId = table.Column<int>(type: "int", nullable: true),
                    MinPayloadTons = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    MaxPayloadTons = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    BaseFare = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    PricePerKm = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ColdChainSurchargePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingRules", x => x.Id);
                    table.CheckConstraint("CK_PricingRules_PayloadRange", "[MinPayloadTons] >= 0 AND [MaxPayloadTons] >= [MinPayloadTons]");
                    table.CheckConstraint("CK_PricingRules_Prices", "[BaseFare] >= 0 AND [PricePerKm] >= 0 AND [ColdChainSurchargePercent] >= 0");
                    table.ForeignKey(
                        name: "FK_PricingRules_VehicleBodyTypes_BodyTypeId",
                        column: x => x.BodyTypeId,
                        principalTable: "VehicleBodyTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PricingRules_VehicleTypes_VehicleTypeId",
                        column: x => x.VehicleTypeId,
                        principalTable: "VehicleTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TripExpenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReceiptImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripExpenses", x => x.Id);
                    table.CheckConstraint("CK_TripExpenses_Amount", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_TripExpenses_AspNetUsers_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TripExpenses_Shipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VehicleMaintenances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    MaintenanceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextServiceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OdometerKm = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ReportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleMaintenances", x => x.Id);
                    table.CheckConstraint("CK_VehicleMaintenances_Cost", "[Cost] >= 0");
                    table.ForeignKey(
                        name: "FK_VehicleMaintenances_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehicleMaintenances_AspNetUsers_ReportedByUserId",
                        column: x => x.ReportedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VehicleMaintenances_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[] { "role-dispatcher-004", "8b3c1a2e-1111-4a00-8000-000000000004", "Dispatcher", "DISPATCHER" });

            migrationBuilder.InsertData(
                table: "PricingRules",
                columns: new[] { "Id", "BaseFare", "BodyTypeId", "ColdChainSurchargePercent", "IsActive", "MaxPayloadTons", "MinPayloadTons", "Name", "PricePerKm", "UpdatedAt", "VehicleTypeId" },
                values: new object[,]
                {
                    { 1, 400000m, null, 0m, true, 2.00m, 0.50m, "Xe tải nhỏ / Van tải (0.5 - 2 tấn)", 14000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 5 },
                    { 2, 700000m, null, 0m, true, 5.00m, 1.00m, "Xe tải nhẹ & trung (1 - 5 tấn)", 19000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1 },
                    { 3, 1100000m, null, 0m, true, 10.00m, 5.10m, "Xe tải nặng (5.1 - 10 tấn)", 26000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1 },
                    { 4, 1600000m, null, 0m, true, 25.00m, 10.10m, "Xe tải siêu trọng (10.1 - 25 tấn)", 34000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1 },
                    { 5, 1200000m, 4, 20.00m, true, 15.00m, 1.00m, "Xe tải đông lạnh bảo ôn (1 - 15 tấn)", 28000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1 },
                    { 6, 900000m, 6, 0m, true, 25.00m, 2.00m, "Xe ben chở vật liệu (2 - 25 tấn)", 25000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 4 },
                    { 7, 2200000m, null, 0m, true, 40.00m, 10.00m, "Xe đầu kéo sơ-mi rơ-moóc (10 - 40 tấn)", 38000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 2 },
                    { 8, 2500000m, null, 0m, true, 40.00m, 15.00m, "Xe Container 20ft / 40ft (15 - 40 tấn)", 42000m, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Operational_Deleted",
                table: "Vehicles",
                columns: new[] { "OperationalStatus", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "UX_Drivers_EmployeeCode",
                table: "Drivers",
                column: "EmployeeCode",
                unique: true,
                filter: "[EmployeeCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_AssignedByUserId",
                table: "Bookings",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverSettlements_DriverId_Year_Month",
                table: "DriverSettlements",
                columns: new[] { "DriverId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceNumber",
                table: "Invoices",
                column: "InvoiceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_ShipmentId",
                table: "Invoices",
                column: "ShipmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_ShipperId",
                table: "Invoices",
                column: "ShipperId");

            migrationBuilder.CreateIndex(
                name: "IX_PricingRules_BodyTypeId",
                table: "PricingRules",
                column: "BodyTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PricingRules_VehicleTypeId",
                table: "PricingRules",
                column: "VehicleTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TripExpenses_RecordedByUserId",
                table: "TripExpenses",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TripExpenses_ShipmentId",
                table: "TripExpenses",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenances_CreatedByUserId",
                table: "VehicleMaintenances",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenances_ReportedByUserId",
                table: "VehicleMaintenances",
                column: "ReportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleMaintenances_VehicleId_Status",
                table: "VehicleMaintenances",
                columns: new[] { "VehicleId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_AspNetUsers_AssignedByUserId",
                table: "Bookings",
                column: "AssignedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_AspNetUsers_AssignedByUserId",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "DriverSettlements");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "PricingRules");

            migrationBuilder.DropTable(
                name: "TripExpenses");

            migrationBuilder.DropTable(
                name: "VehicleMaintenances");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Operational_Deleted",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "UX_Drivers_EmployeeCode",
                table: "Drivers");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_AssignedByUserId",
                table: "Bookings");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "role-dispatcher-004");

            migrationBuilder.DropColumn(
                name: "CurrentOdometerKm",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "HomeDepot",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "OperationalStatus",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "FinalPrice",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "PaymentStatus",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "QuotedPrice",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "AvailabilityStatus",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "BaseDepot",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "BaseSalary",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "EmployeeCode",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "HireDate",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "TripAllowanceRate",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "DispatchNote",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "DriverConfirmedAt",
                table: "Bookings");

            migrationBuilder.AlterColumn<int>(
                name: "DriverId",
                table: "Vehicles",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
