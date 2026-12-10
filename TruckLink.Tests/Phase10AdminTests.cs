using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase10AdminTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase10AdminTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Admin_CanApproveDriverAndVehicle_ManageCatalog_ResolveDispute_And_WriteAuditLogs()
    {
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(
            _factory, "p10_drv", "C", AccountVerificationStatus.Pending);
        await TestFleetHelper.RegisterShipperAsync(_factory, "p10_shp");

        int driverId = driver.Id;
        int vehicleId;
        int complaintId;
        int shipmentId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

            var vehicle = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51K{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 5.0m,
                VerificationStatus = VehicleVerificationStatus.Pending
            };
            db.Vehicles.Add(vehicle);

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-P10-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                ShipperId = shipper.Id,
                AssignedDriverId = driver.Id,
                AssignedVehicle = vehicle,
                CargoName = "Hàng kiểm thử Admin",
                CargoType = "Hàng tiêu dùng & FMCG",
                WeightTons = 3.0m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Cầu Giấy",
                DeliveryProvince = "Bắc Ninh",
                DeliveryAddress = "Từ Sơn",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 3500000m,
                Status = ShipmentStatus.Disputed,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 3.0m }
            };
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync();

            var complaint = new Complaint
            {
                ShipmentId = shipment.Id,
                ReporterUserId = shipper.UserId,
                AgainstUserId = driver.UserId,
                Category = ComplaintCategory.LateDelivery,
                Title = "Khiếu nại P10",
                Description = "Cần Admin phân xử",
                Status = ComplaintStatus.Open
            };
            db.Complaints.Add(complaint);
            await db.SaveChangesAsync();

            vehicleId = vehicle.Id;
            shipmentId = shipment.Id;
            complaintId = complaint.Id;
        }

        var unauthApprove = await TestAntiForgeryHelper.PostFormAsync(
            driverClient, "/Driver/Dashboard", $"/Admin/Drivers/Approve/{driverId}", new());
        Assert.Equal(HttpStatusCode.Redirect, unauthApprove.StatusCode);
        Assert.Contains("/Account/AccessDenied", unauthApprove.Headers.Location?.ToString() ?? string.Empty);

        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);

        var dashResp = await adminClient.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);

        var approveDrv = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, $"/Admin/Drivers/Details/{driverId}", $"/Admin/Drivers/Approve/{driverId}", new());
        Assert.Equal(HttpStatusCode.Redirect, approveDrv.StatusCode);

        var approveVeh = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, $"/Admin/Vehicles/Details/{vehicleId}", $"/Admin/Vehicles/Approve/{vehicleId}", new());
        Assert.Equal(HttpStatusCode.Redirect, approveVeh.StatusCode);

        var bodyCode = $"TANK_{Random.Shared.Next(100, 999)}";
        var addBody = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, "/Admin/VehicleCatalog", "/Admin/VehicleCatalog/AddBodyType", new()
            {
                ["code"] = bodyCode,
                ["name"] = "Bồn chở chất lỏng"
            });
        Assert.Equal(HttpStatusCode.Redirect, addBody.StatusCode);

        var resolveComp = await TestAntiForgeryHelper.PostFormAsync(
            adminClient, $"/Admin/Complaints/Details/{complaintId}", $"/Admin/Complaints/Resolve/{complaintId}", new()
            {
                ["newStatus"] = ((byte)ComplaintStatus.Resolved).ToString(),
                ["finalShipmentStatus"] = ((byte)ShipmentStatus.Completed).ToString(),
                ["resolutionNote"] = "Hai bên đã thống nhất nghiệm thu."
            });
        Assert.Equal(HttpStatusCode.Redirect, resolveComp.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var drvAfter = await verifyDb.Drivers.FirstAsync(d => d.Id == driverId);
        var vehAfter = await verifyDb.Vehicles.FirstAsync(v => v.Id == vehicleId);
        var shipAfter = await verifyDb.Shipments.FirstAsync(s => s.Id == shipmentId);
        var compAfter = await verifyDb.Complaints.FirstAsync(c => c.Id == complaintId);
        var bodyExists = await verifyDb.VehicleBodyTypes.AnyAsync(b => b.Code == bodyCode);
        var auditCount = await verifyDb.AdminAuditLogs.CountAsync(a =>
            (a.TargetEntity == "Driver" && a.TargetEntityId == driverId.ToString()) ||
            (a.TargetEntity == "Vehicle" && a.TargetEntityId == vehicleId.ToString()) ||
            (a.TargetEntity == "Complaint" && a.TargetEntityId == complaintId.ToString()));

        Assert.Equal(AccountVerificationStatus.Verified, drvAfter.VerificationStatus);
        Assert.Equal(VehicleVerificationStatus.Verified, vehAfter.VerificationStatus);
        Assert.Equal(ShipmentStatus.Completed, shipAfter.Status);
        Assert.Equal(ComplaintStatus.Resolved, compAfter.Status);
        Assert.True(bodyExists);
        Assert.Equal(3, auditCount);
    }
}
