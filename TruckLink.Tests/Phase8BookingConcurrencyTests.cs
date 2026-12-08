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
    public async Task ConcurrentAcceptShipment_FourDriversAtOnce_OnlyOneSucceeds_And_ShipperSeesDriverInfo()
    {
        var shipperEmail = $"p8_shp_{Guid.NewGuid():N}@trucklink.vn";
        var shipperClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(shipperClient, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Shipper FCFS",
            ["PhoneNumber"] = "0901119999",
            ["Email"] = shipperEmail,
            ["Address"] = "TP. Hồ Chí Minh",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });

        var driverAccounts = new List<(string UserId, int DriverId, int VehicleId, string Phone, string Plate)>();
        for (var i = 0; i < 4; i++)
        {
            var email = $"p8_drv_{i}_{Guid.NewGuid():N}@trucklink.vn";
            var c = _factory.CreateAutoClient();
            await TestAntiForgeryHelper.PostFormAsync(c, "/Account/Register", "/Account/Register", new()
            {
                ["SelectedRole"] = "Driver",
                ["FullName"] = $"Tài xế FCFS {i}",
                ["PhoneNumber"] = $"098800010{i}",
                ["Email"] = email,
                ["Password"] = "DriverPass123",
                ["ConfirmPassword"] = "DriverPass123"
            });
        }

        int shipmentId;
        byte[] initialRowVersion;
        string shipperUserId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.Include(s => s.User).FirstAsync(s => s.User.Email == shipperEmail);
            shipperUserId = shipper.UserId;

            var recentDrivers = await db.Drivers
                .Include(d => d.User)
                .Where(d => d.User.Email!.StartsWith("p8_drv_"))
                .OrderByDescending(d => d.Id)
                .Take(4)
                .ToListAsync();

            foreach (var d in recentDrivers)
            {
                d.VerificationStatus = AccountVerificationStatus.Verified;
                var plate = $"51F{Random.Shared.Next(10000, 99999)}";
                var v = new Vehicle
                {
                    DriverId = d.Id,
                    LicensePlate = plate,
                    VehicleTypeId = 1,
                    BodyTypeId = 1,
                    PayloadCapacityTons = 8.0m,
                    VerificationStatus = VehicleVerificationStatus.Verified,
                    IsAvailable = true
                };
                db.Vehicles.Add(v);
                await db.SaveChangesAsync();
                driverAccounts.Add((d.UserId, d.Id, v.Id, d.User.PhoneNumber!, plate));
            }

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-FCFS-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Hàng đồng thời FCFS",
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

        // Trước khi nhận, Shipper KHÔNG thấy thông tin tài xế
        var beforeHtml = WebUtility.HtmlDecode(await shipperClient.GetStringAsync($"/Shipper/Shipments/Details/{shipmentId}"));
        Assert.Contains("sẽ hiển thị tại đây ngay sau khi có tài xế nhận chuyến thành công", beforeHtml);

        // Chạy đồng thời 4 luồng nhận cùng 1 chuyến với DbContext scope riêng
        var tasks = driverAccounts.Select(async d =>
        {
            using var scope = _factory.Services.CreateScope();
            var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
            return await bookingService.AcceptShipmentAsync(shipmentId, d.VehicleId, d.UserId, initialRowVersion);
        }).ToList();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(3, results.Count(r => !r.Succeeded));

        // Kiểm tra DB chỉ có đúng 1 Booking Active và Shipper có Notification
        string winnerPhone;
        string winnerPlate;
        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var bookings = await db.Bookings.Where(b => b.ShipmentId == shipmentId).ToListAsync();
            Assert.Single(bookings);
            Assert.Equal(BookingStatus.Active, bookings[0].Status);

            var winner = driverAccounts.First(d => d.DriverId == bookings[0].DriverId);
            winnerPhone = winner.Phone;
            winnerPlate = winner.Plate;

            var notifs = await db.Notifications
                .Where(n => n.UserId == shipperUserId && n.RelatedEntityId == shipmentId)
                .ToListAsync();
            Assert.Single(notifs);
        }

        // Sau khi nhận thành công, Shipper xem được SĐT và biển số của đúng tài xế thắng
        var afterHtml = WebUtility.HtmlDecode(await shipperClient.GetStringAsync($"/Shipper/Shipments/Details/{shipmentId}"));
        Assert.Contains(winnerPhone, afterHtml);
        Assert.Contains(winnerPlate, afterHtml);
    }

    [Fact]
    public async Task AcceptShipment_Rejects_UnverifiedDriver_MismatchedVehicle_And_CancelledShipment()
    {
        var shipperEmail = $"p8_err_s_{Guid.NewGuid():N}@trucklink.vn";
        var sClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(sClient, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Shipper Error Cases",
            ["PhoneNumber"] = "0901231231",
            ["Email"] = shipperEmail,
            ["Address"] = "Đà Nẵng",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });

        var drvEmail = $"p8_err_d_{Guid.NewGuid():N}@trucklink.vn";
        var dClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(dClient, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = "Driver Error Cases",
            ["PhoneNumber"] = "0904564564",
            ["Email"] = drvEmail,
            ["Password"] = "DriverPass123",
            ["ConfirmPassword"] = "DriverPass123"
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

        var shipper = await db.Shippers.Include(s => s.User).FirstAsync(s => s.User.Email == shipperEmail);
        var driver = await db.Drivers.Include(d => d.User).FirstAsync(d => d.User.Email == drvEmail);

        var smallVehicle = new Vehicle
        {
            DriverId = driver.Id,
            LicensePlate = $"43C{Random.Shared.Next(10000, 99999)}",
            VehicleTypeId = 1,
            BodyTypeId = 1,
            PayloadCapacityTons = 2.0m,
            VerificationStatus = VehicleVerificationStatus.Verified,
            IsAvailable = true
        };
        db.Vehicles.Add(smallVehicle);

        var openHeavyShipment = new Shipment
        {
            ShipmentCode = $"TL-P8E1-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            ShipperId = shipper.Id,
            CargoName = "Hàng nặng",
            CargoType = "Vật liệu xây dựng & Sắt thép",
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
            CargoType = "Hàng tiêu dùng & FMCG",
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

        // 1. Tài xế chưa xác minh bị từ chối
        var r1 = await bookingService.AcceptShipmentAsync(openHeavyShipment.Id, smallVehicle.Id, driver.UserId);
        Assert.False(r1.Succeeded);
        Assert.Contains("chưa được Quản trị viên xác minh", r1.Message);

        // Duyệt tài xế
        driver.VerificationStatus = AccountVerificationStatus.Verified;
        await db.SaveChangesAsync();

        // 2. Xe 2 tấn không phù hợp chuyến yêu cầu 8 tấn
        var r2 = await bookingService.AcceptShipmentAsync(openHeavyShipment.Id, smallVehicle.Id, driver.UserId);
        Assert.False(r2.Succeeded);
        Assert.Contains("không phù hợp", r2.Message);

        // 3. Chuyến đã bị hủy
        var r3 = await bookingService.AcceptShipmentAsync(cancelledShipment.Id, smallVehicle.Id, driver.UserId);
        Assert.False(r3.Succeeded);
        Assert.Contains("đã bị hủy", r3.Message);
    }
}
