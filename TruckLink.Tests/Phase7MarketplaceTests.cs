using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase7MarketplaceTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase7MarketplaceTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Marketplace_FiltersByCriteria_And_BackendEnforcesVehicleCompatibility()
    {
        var shipperEmail = $"p7_shp_{Guid.NewGuid():N}@trucklink.vn";
        var shipperClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(shipperClient, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Shipper Marketplace",
            ["PhoneNumber"] = "0901000200",
            ["Email"] = shipperEmail,
            ["Address"] = "Hà Nội",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });

        var driverEmail = $"p7_drv_{Guid.NewGuid():N}@trucklink.vn";
        var driverClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(driverClient, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = "Driver Marketplace",
            ["PhoneNumber"] = "0903000400",
            ["Email"] = driverEmail,
            ["Password"] = "DriverPass123",
            ["ConfirmPassword"] = "DriverPass123"
        });

        int shipmentMatchId;
        int shipmentTooHeavyId;
        int shipmentColdId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var shipper = await db.Shippers.Include(s => s.User).FirstAsync(s => s.User.Email == shipperEmail);
            var driver = await db.Drivers.Include(d => d.User).FirstAsync(d => d.User.Email == driverEmail);

            driver.VerificationStatus = AccountVerificationStatus.Verified;

            // Tài xế có 1 xe tải 5 tấn thùng kín đã duyệt
            db.Vehicles.Add(new Vehicle
            {
                DriverId = driver.Id,
                LicensePlate = $"51D{Random.Shared.Next(10000, 99999)}",
                VehicleTypeId = 1, // Xe tải
                BodyTypeId = 2,    // Thùng kín
                LoadCapacityId = 4,
                PayloadCapacityTons = 5.0m,
                VerificationStatus = VehicleVerificationStatus.Verified,
                IsAvailable = true
            });

            var sMatch = new Shipment
            {
                ShipmentCode = $"TL-P7M-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Linh kiện P7 phù hợp",
                CargoType = "Hàng tiêu dùng & FMCG",
                WeightTons = 4.5m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Kho Bắc Thăng Long",
                DeliveryProvince = "Đà Nẵng",
                DeliveryAddress = "KCN Hòa Khánh",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 8500000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement
                {
                    RequiredVehicleTypeId = 1, // Xe tải
                    RequiredBodyTypeId = 2,    // Thùng kín
                    MinPayloadTons = 5.0m
                }
            };

            var sTooHeavy = new Shipment
            {
                ShipmentCode = $"TL-P7H-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Thép cuộn P7 quá tải",
                CargoType = "Vật liệu xây dựng & Sắt thép",
                WeightTons = 9.5m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Đông Anh",
                DeliveryProvince = "Đà Nẵng",
                DeliveryAddress = "Liên Chiểu",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(3),
                OfferedPrice = 15000000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement
                {
                    RequiredVehicleTypeId = 1,
                    RequiredBodyTypeId = 2,
                    MinPayloadTons = 10.0m // Lớn hơn xe 5 tấn
                }
            };

            var sCold = new Shipment
            {
                ShipmentCode = $"TL-P7C-{Guid.NewGuid().ToString("N")[..5].ToUpper()}",
                ShipperId = shipper.Id,
                CargoName = "Hải sản P7 đông lạnh",
                CargoType = "Hàng đông lạnh & Thủy hải sản",
                WeightTons = 3.0m,
                PickupProvince = "Hà Nội",
                PickupAddress = "Thanh Trì",
                DeliveryProvince = "Đà Nẵng",
                DeliveryAddress = "Sơn Trà",
                PickupTime = DateTime.UtcNow.AddDays(1),
                ExpectedDeliveryTime = DateTime.UtcNow.AddDays(2),
                OfferedPrice = 11000000m,
                Status = ShipmentStatus.Open,
                Requirement = new ShipmentRequirement
                {
                    RequiredVehicleTypeId = 1,
                    RequiredBodyTypeId = 4, // Đông lạnh (xe driver là thùng kín = 2)
                    MinPayloadTons = 3.0m
                }
            };

            db.Shipments.AddRange(sMatch, sTooHeavy, sCold);
            await db.SaveChangesAsync();

            shipmentMatchId = sMatch.Id;
            shipmentTooHeavyId = sTooHeavy.Id;
            shipmentColdId = sCold.Id;
        }

        // 1. Lọc kết hợp tuyến đường + bật "Chỉ hiện chuyến phù hợp với xe đã duyệt của tôi"
        var url = "/Driver/Marketplace?PickupProvince=H%C3%A0%20N%E1%BB%99i&DeliveryProvince=%C4%90%C3%A0%20N%E1%BA%B5ng&OnlyCompatibleWithMyVehicles=true";
        var resp = await driverClient.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var html = WebUtility.HtmlDecode(await resp.Content.ReadAsStringAsync());
        Assert.Contains("Linh kiện P7 phù hợp", html);
        Assert.DoesNotContain("Thép cuộn P7 quá tải", html);
        Assert.DoesNotContain("Hải sản P7 đông lạnh", html);

        // 2. Chi tiết chuyến quá tải phải báo lý do không phù hợp và không cho chọn xe 5T
        var heavyDetails = await driverClient.GetAsync($"/Driver/Marketplace/Details/{shipmentTooHeavyId}");
        Assert.Equal(HttpStatusCode.OK, heavyDetails.StatusCode);
        var heavyHtml = WebUtility.HtmlDecode(await heavyDetails.Content.ReadAsStringAsync());
        Assert.Contains("nhỏ hơn mức tối thiểu", heavyHtml);

        // 3. Chi tiết chuyến đông lạnh phải báo không đúng kiểu thùng
        var coldDetails = await driverClient.GetAsync($"/Driver/Marketplace/Details/{shipmentColdId}");
        Assert.Equal(HttpStatusCode.OK, coldDetails.StatusCode);
        var coldHtml = WebUtility.HtmlDecode(await coldDetails.Content.ReadAsStringAsync());
        Assert.Contains("Không đúng kiểu thùng xe yêu cầu", coldHtml);

        // 4. Chi tiết chuyến phù hợp cho phép nhận chuyến
        var matchDetails = await driverClient.GetAsync($"/Driver/Marketplace/Details/{shipmentMatchId}");
        Assert.Equal(HttpStatusCode.OK, matchDetails.StatusCode);
        var matchHtml = WebUtility.HtmlDecode(await matchDetails.Content.ReadAsStringAsync());
        Assert.Contains("Nhận chuyến ngay", matchHtml);
    }
}
