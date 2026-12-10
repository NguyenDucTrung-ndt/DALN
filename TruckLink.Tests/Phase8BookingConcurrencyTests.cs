using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase8BookingConcurrencyTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase8BookingConcurrencyTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ConcurrentDispatchAssignment_FourDispatchersAtOnce_OnlyOneSucceeds_And_ShipperSeesDriverInfo()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "p8_shp");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);

        var dispatchPairs = new List<(string Phone, string Plate, int DriverId, int VehicleId)>();
        for (var i = 0; i < 4; i++)
        {
            var (drv, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, $"p8_drv_{i}", "C");
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var plate = $"51F{Random.Shared.Next(10000, 99999)}";
            var v = new Vehicle
            {
                DriverId = drv.Id,
                LicensePlate = plate,
                VehicleTypeId = 1,
                BodyTypeId = 1,
                PayloadCapacityTons = 8.0m,
                HomeDepot = "TP. Hồ Chí Minh",
                InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                VerificationStatus = VehicleVerificationStatus.Verified,
                OperationalStatus = VehicleOperationalStatus.Ready,
                IsAvailable = true
            };
            db.Vehicles.Add(v);
            await db.SaveChangesAsync();
            dispatchPairs.Add((drv.User.PhoneNumber!, plate, drv.Id, v.Id));
        }

        int shipmentId;
        byte[] initialRowVersion;
        string shipperUserId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.Include(s => s.User).OrderByDescending(s => s.Id).FirstAsync();
            shipperUserId = shipper.UserId;

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-DISP-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Hàng điều phối đồng thời",
                CargoType = "Hàng tiêu dùng & FMCG",
                WeightTons = 5.0m,
                PickupProvince = "TP. Hồ Chí Minh",
                PickupAddress = "KCN Vĩnh Lộc",
                DeliveryProvince = "Bình Dương",
                DeliveryAddress = "KCN VSIP 1",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 4500000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement
                {
                    RequiredVehicleTypeId = 1,
                    RequiredBodyTypeId = 1,
                    MinPayloadTons = 5.0m
                }
            };
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync();

            shipmentId = shipment.Id;
            initialRowVersion = shipment.RowVersion;
        }

        // Trước khi điều xe, Shipper KHÔNG thấy thông tin tài xế
        var beforeHtml = WebUtility.HtmlDecode(await shipperClient.GetStringAsync($"/Shipper/Shipments/Details/{shipmentId}"));
        Assert.Contains("sẽ hiển thị tại đây ngay sau khi có tài xế nhận chuyến thành công", beforeHtml);

        // Chạy đồng thời 4 luồng điều phối cùng 1 đơn hàng
        var tasks = dispatchPairs.Select(async pair =>
        {
            using var scope = _factory.Services.CreateScope();
            var dispatchService = scope.ServiceProvider.GetRequiredService<IDispatchService>();
            return await dispatchService.AssignShipmentAsync(
                shipmentId, pair.VehicleId, pair.DriverId, 4600000m, dispatcherUser.Id, "Ưu tiên", initialRowVersion);
        }).ToList();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(3, results.Count(r => !r.Succeeded));

        string winnerPhone;
        string winnerPlate;
        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var bookings = await db.Bookings.Where(b => b.ShipmentId == shipmentId).ToListAsync();
            Assert.Single(bookings);
            Assert.Equal(BookingStatus.Active, bookings[0].Status);

            var winner = dispatchPairs.First(p => p.DriverId == bookings[0].DriverId);
            winnerPhone = winner.Phone;
            winnerPlate = winner.Plate;

            var notifs = await db.Notifications
                .Where(n => n.UserId == shipperUserId && n.RelatedEntityId == shipmentId)
                .ToListAsync();
            Assert.Single(notifs);
        }

        var afterHtml = WebUtility.HtmlDecode(await shipperClient.GetStringAsync($"/Shipper/Shipments/Details/{shipmentId}"));
        Assert.Contains(winnerPhone, afterHtml);
        Assert.Contains(winnerPlate, afterHtml);
    }

    [Fact]
    public async Task DispatchAssign_Rejects_BadLicense_MaintenanceVehicle_And_CancelledShipment()
    {
        await TestFleetHelper.RegisterShipperAsync(_factory, "p8_err_s");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        var (drvB2, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p8_err_b2", "B2");
        var (drvC, _) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p8_err_c", "C");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dispatchService = scope.ServiceProvider.GetRequiredService<IDispatchService>();
        var shipper = await db.Shippers.OrderByDescending(s => s.Id).FirstAsync();

        var truck8T = new Vehicle
        {
            DriverId = drvC.Id,
            LicensePlate = $"43C{Random.Shared.Next(10000, 99999)}",
            VehicleTypeId = 1,
            BodyTypeId = 1,
            PayloadCapacityTons = 8.0m,
            HomeDepot = "Đà Nẵng",
            InspectionExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            VerificationStatus = VehicleVerificationStatus.Verified,
            OperationalStatus = VehicleOperationalStatus.Ready,
            IsAvailable = true
        };
        var truckMaint = new Vehicle
        {
            DriverId = null,
            LicensePlate = $"43M{Random.Shared.Next(10000, 99999)}",
            VehicleTypeId = 1,
            BodyTypeId = 1,
            PayloadCapacityTons = 8.0m,
            HomeDepot = "Đà Nẵng",
            VerificationStatus = VehicleVerificationStatus.Verified,
            OperationalStatus = VehicleOperationalStatus.Maintenance,
            IsAvailable = false
        };
        db.Vehicles.AddRange(truck8T, truckMaint);

        var openHeavyShipment = new Shipment
        {
            ShipmentCode = $"TL-P8E1-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            ShipperId = shipper.Id,
            CargoName = "Hàng 8 tấn",
            CargoType = "Vật liệu xây dựng",
            WeightTons = 8.0m,
            PickupProvince = "Đà Nẵng",
            PickupAddress = "Hòa Vang",
            DeliveryProvince = "Quảng Nam",
            DeliveryAddress = "Tam Kỳ",
            PickupTime = DateTime.UtcNow.AddDays(1),
            ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
            OfferedPrice = 5000000m,
            Status = ShipmentStatus.Open,
            Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 8.0m }
        };
        var cancelledShipment = new Shipment
        {
            ShipmentCode = $"TL-P8E2-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            ShipperId = shipper.Id,
            CargoName = "Hàng đã hủy",
            CargoType = "FMCG",
            WeightTons = 1.0m,
            PickupProvince = "Đà Nẵng",
            PickupAddress = "Hải Châu",
            DeliveryProvince = "Thừa Thiên Huế",
            DeliveryAddress = "Phú Bài",
            PickupTime = DateTime.UtcNow.AddDays(1),
            ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
            OfferedPrice = 2000000m,
            Status = ShipmentStatus.Cancelled,
            Requirement = new ShipmentRequirement { RequiredVehicleTypeId = 1, MinPayloadTons = 1.0m }
        };
        db.Shipments.AddRange(openHeavyShipment, cancelledShipment);
        await db.SaveChangesAsync();

        // 1. Tài xế hạng B2 bị chặn lái xe 8 tấn
        var r1 = await dispatchService.AssignShipmentAsync(openHeavyShipment.Id, truck8T.Id, drvB2.Id, null, dispatcherUser.Id, null);
        Assert.False(r1.Succeeded);
        Assert.Contains("GPLX hạng C trở lên", r1.Message);

        // 2. Xe đang bảo trì bị chặn điều xe
        var r2 = await dispatchService.AssignShipmentAsync(openHeavyShipment.Id, truckMaint.Id, drvC.Id, null, dispatcherUser.Id, null);
        Assert.False(r2.Succeeded);
        Assert.Contains("bảo dưỡng", r2.Message);

        // 3. Đơn đã hủy bị chặn
        var r3 = await dispatchService.AssignShipmentAsync(cancelledShipment.Id, truck8T.Id, drvC.Id, null, dispatcherUser.Id, null);
        Assert.False(r3.Succeeded);
        Assert.Contains("đã được điều phối hoặc đã đóng", r3.Message);
    }
}
