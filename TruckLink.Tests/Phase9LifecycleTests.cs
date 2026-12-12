using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase9LifecycleTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase9LifecycleTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static ByteArrayContent CreatePngContent()
    {
        byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        var c = new ByteArrayContent(pngHeader);
        c.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        return c;
    }

    [Fact]
    public async Task FullShipmentLifecycle_EnforcesTransitionRules_RecordsHistory_Proof_Invoice_And_Review()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "p9_shp");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p9_drv", "C");

        int shipmentId;
        int driverId = driver.Id;
        int vehicleId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

            var vehicle = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"29H{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 5.0m,
                HomeDepot = "Hà Nội",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.Add(vehicle);

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-P9-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Hàng vòng đời 9 trạng thái",
                CargoType = "Hàng tiêu dùng & FMCG",
                WeightTons = 4.0m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Gia Lâm",
                DeliveryProvince = "Hải Phòng",
                DeliveryAddress = "Lê Chân",
                PickupTime = DateTime.Now.AddHours(-2),
                ExpectedDeliveryTime = DateTime.Now.AddMinutes(30),
                OfferedPrice = 6000000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 4.0m }
            };
            shipment.StatusHistories.Add(new ShipmentStatusHistory
            {
                ChangedByUserId = shipper.UserId,
                OldStatus = null,
                NewStatus = ShipmentStatus.Open,
                Note = "Tạo chuyến"
            });

            db.Shipments.Add(shipment);
            await db.SaveChangesAsync();
            shipmentId = shipment.Id;
            vehicleId = vehicle.Id;

            var dispatchService = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            var assignRes = await dispatchService.AssignShipmentAsync(shipmentId, vehicleId, driverId, 6000000m, dispatcherUser.Id, "Ưu tiên giao đúng giờ");
            Assert.True(assignRes.Succeeded);
        }

        // 1. Chặn nhảy cóc Assigned -> Delivered
        var skipResp = await TestAntiForgeryHelper.PostFormAsync(
            driverClient,
            $"/Driver/Trips/Details/{shipmentId}",
            $"/Driver/Trips/UpdateStatus/{shipmentId}",
            new()
            {
                ["targetStatus"] = ((byte)ShipmentStatus.Delivered).ToString(),
                ["note"] = "Thử nhảy cóc"
            });
        Assert.Equal(HttpStatusCode.Redirect, skipResp.StatusCode);

        // Chặn Shipper xác nhận Completed khi chưa Delivered
        var earlyComplete = await TestAntiForgeryHelper.PostFormAsync(
            shipperClient,
            $"/Shipper/Shipments/Details/{shipmentId}",
            $"/Shipper/Shipments/ConfirmCompleted/{shipmentId}",
            new());
        Assert.Equal(HttpStatusCode.Redirect, earlyComplete.StatusCode);

        using (var checkScope = _factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var s = await db.Shipments.FirstAsync(x => x.Id == shipmentId);
            Assert.Equal(ShipmentStatus.Assigned, s.Status);
        }

        // 2. Đi đúng quy trình: GoingToPickup -> PickedUp -> InTransit -> Delivered (kèm ảnh)
        foreach (var nextState in new[] { ShipmentStatus.GoingToPickup, ShipmentStatus.PickedUp, ShipmentStatus.InTransit })
        {
            await TestAntiForgeryHelper.PostFormAsync(
                driverClient,
                $"/Driver/Trips/Details/{shipmentId}",
                $"/Driver/Trips/UpdateStatus/{shipmentId}",
                new()
                {
                    ["targetStatus"] = ((byte)nextState).ToString(),
                    ["note"] = $"Cập nhật {nextState}"
                });
        }

        var deliverToken = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, $"/Driver/Trips/Details/{shipmentId}");
        using (var form = new MultipartFormDataContent
        {
            { new StringContent(deliverToken), "__RequestVerificationToken" },
            { new StringContent(((byte)ShipmentStatus.Delivered).ToString()), "targetStatus" },
            { new StringContent("Đã bàn giao đủ hàng cho người nhận."), "note" },
            { CreatePngContent(), "proofImage", "delivery-proof.png" }
        })
        {
            var delivResp = await driverClient.PostAsync($"/Driver/Trips/UpdateStatus/{shipmentId}", form);
            Assert.Equal(HttpStatusCode.Redirect, delivResp.StatusCode);
        }

        // 3. Shipper xác nhận Hoàn thành -> tự động sinh Invoice & Booking = Completed
        var completeResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperClient,
            $"/Shipper/Shipments/Details/{shipmentId}",
            $"/Shipper/Shipments/ConfirmCompleted/{shipmentId}",
            new());
        Assert.Equal(HttpStatusCode.Redirect, completeResp.StatusCode);

        // 4. Shipper đánh giá 5 sao -> cập nhật Driver.AverageRating
        var reviewResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperClient,
            $"/Shipper/Shipments/Details/{shipmentId}",
            "/Shipper/Reviews/Create",
            new()
            {
                ["shipmentId"] = shipmentId.ToString(),
                ["rating"] = "5",
                ["comment"] = "Giao hàng đúng hẹn, cẩn thận."
            });
        Assert.Equal(HttpStatusCode.Redirect, reviewResp.StatusCode);

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var finalShipment = await db.Shipments
                .Include(s => s.StatusHistories)
                .Include(s => s.Bookings)
                .Include(s => s.Reviews)
                .Include(s => s.Invoice)
                .FirstAsync(s => s.Id == shipmentId);

            Assert.Equal(ShipmentStatus.Completed, finalShipment.Status);
            Assert.Equal(7, finalShipment.StatusHistories.Count);
            Assert.Contains(finalShipment.StatusHistories, h => h.NewStatus == ShipmentStatus.Delivered && !string.IsNullOrWhiteSpace(h.ProofImageUrl));
            Assert.All(finalShipment.Bookings, b => Assert.Equal(BookingStatus.Completed, b.Status));
            Assert.Single(finalShipment.Reviews);
            Assert.NotNull(finalShipment.Invoice);
            Assert.Equal(6000000m, finalShipment.Invoice!.Amount);

            var finalDriver = await db.Drivers.FirstAsync(d => d.Id == driverId);
            Assert.Equal(1, finalDriver.CompletedTripsCount);
            Assert.Equal(5.00m, finalDriver.AverageRating);
        }
    }

    [Fact]
    public async Task ReportDispute_CreatesComplaint_And_TransitionsShipmentToDisputed()
    {
        var sClient = await TestFleetHelper.RegisterShipperAsync(_factory, "p9_dis_s");
        var (driver, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p9_dis_d", "C");

        int shipmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

            var vehicle = new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51G{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 5.0m,
                VerificationStatus = VehicleVerificationStatus.Verified,
                IsAvailable = true
            };
            db.Vehicles.Add(vehicle);

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-DIS-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                ShipperId = shipper.Id,
                AssignedDriverId = driver.Id,
                AssignedVehicle = vehicle,
                CargoName = "Hàng tranh chấp",
                CargoType = "Hàng tiêu dùng & FMCG",
                WeightTons = 2.0m,
                PickupProvince = "TP. Hồ Chí Minh",
                PickupAddress = "Quận 1",
                DeliveryProvince = "Đồng Nai",
                DeliveryAddress = "Biên Hòa",
                PickupTime = DateTime.Now.AddHours(-2),
                ExpectedDeliveryTime = DateTime.Now.AddMinutes(30),
                OfferedPrice = 3000000m,
                Status = ShipmentStatus.Delivered,
                Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 2.0m }
            };
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync();
            shipmentId = shipment.Id;
        }

        var disputeResp = await TestAntiForgeryHelper.PostFormAsync(
            sClient,
            $"/Shipper/Shipments/Details/{shipmentId}",
            "/Shipper/Complaints/Create",
            new()
            {
                ["shipmentId"] = shipmentId.ToString(),
                ["category"] = ((byte)ComplaintCategory.CargoDamage).ToString(),
                ["title"] = "Thiếu 2 kiện hàng khi giao",
                ["description"] = "Biên bản giao nhận thiếu 2 thùng so với lúc xuất kho."
            });
        Assert.Equal(HttpStatusCode.Redirect, disputeResp.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var updated = await verifyDb.Shipments.Include(s => s.Complaints).FirstAsync(s => s.Id == shipmentId);
        Assert.Equal(ShipmentStatus.Disputed, updated.Status);
        Assert.Single(updated.Complaints);
    }
}
