using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase6ShipperShipmentTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase6ShipperShipmentTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> RegisterShipperAsync(string prefix)
    {
        var client = _factory.CreateAutoClient();
        var email = $"{prefix}_{Guid.NewGuid():N}@trucklink.vn";
        var resp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = $"Chủ hàng {prefix}",
            ["PhoneNumber"] = "0911223344",
            ["Email"] = email,
            ["Address"] = "KCN Tân Bình, TP. Hồ Chí Minh",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }

    [Fact]
    public async Task Shipper_CanCreate_Edit_And_Cancel_Shipment_And_OtherShipper_IsBlocked()
    {
        var shipperA = await RegisterShipperAsync("p6_ownerA");
        var shipperB = await RegisterShipperAsync("p6_otherB");

        var pickup = DateTime.Now.AddDays(1);
        var delivery = DateTime.Now.AddDays(2);

        // 1. Đăng chuyến hợp lệ
        var createResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperA,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Gạo xuất khẩu ST25",
                ["CargoType"] = "Nông sản & Thực phẩm khô",
                ["WeightTons"] = "8.0",
                ["PickupProvince"] = "Cần Thơ",
                ["PickupAddress"] = "Kho Cảng Cái Cui",
                ["DeliveryProvince"] = "TP. Hồ Chí Minh",
                ["DeliveryAddress"] = "Cảng Cát Lái",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "9500000",
                ["RequiredVehicleTypeId"] = "1", // Xe tải
                ["RequiredBodyTypeId"] = "1",    // Mui bạt
                ["MinPayloadTons"] = "8.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);
        var location = createResp.Headers.Location?.ToString() ?? string.Empty;
        Assert.Contains("/Shipper/Shipments/Details/", location);
        var shipmentId = int.Parse(location.Split('/').Last());

        // 2. Kiểm tra DB có đủ Shipment + Requirement + StatusHistory
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.Shipments
                .Include(s => s.Requirement)
                .Include(s => s.StatusHistories)
                .FirstOrDefaultAsync(s => s.Id == shipmentId);
            Assert.NotNull(saved);
            Assert.Equal(ShipmentStatus.Open, saved!.Status);
            Assert.NotNull(saved.Requirement);
            Assert.Single(saved.StatusHistories);
        }

        // 3. Shipper B không thể xem/sửa/hủy chuyến của Shipper A
        var bDetails = await shipperB.GetAsync($"/Shipper/Shipments/Details/{shipmentId}");
        Assert.Equal(HttpStatusCode.Redirect, bDetails.StatusCode);
        Assert.Contains("/Account/AccessDenied", bDetails.Headers.Location?.ToString() ?? string.Empty);

        // 4. Shipper A sửa chuyến khi còn Open
        var editResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperA,
            $"/Shipper/Shipments/Edit/{shipmentId}",
            $"/Shipper/Shipments/Edit/{shipmentId}",
            new()
            {
                ["CargoName"] = "Gạo xuất khẩu ST25 (Đóng bao 50kg)",
                ["CargoType"] = "Nông sản & Thực phẩm khô",
                ["WeightTons"] = "8.0",
                ["PickupProvince"] = "Cần Thơ",
                ["PickupAddress"] = "Kho Cảng Cái Cui",
                ["DeliveryProvince"] = "TP. Hồ Chí Minh",
                ["DeliveryAddress"] = "Cảng Cát Lái",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "10200000",
                ["RequiredVehicleTypeId"] = "1",
                ["RequiredBodyTypeId"] = "1",
                ["MinPayloadTons"] = "8.0"
            });
        Assert.Equal(HttpStatusCode.Redirect, editResp.StatusCode);

        // 5. Shipper A hủy chuyến kèm lý do
        var cancelResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperA,
            $"/Shipper/Shipments/Details/{shipmentId}",
            $"/Shipper/Shipments/Cancel/{shipmentId}",
            new()
            {
                ["cancellationReason"] = "Thay đổi kế hoạch xuất hàng"
            });
        Assert.Equal(HttpStatusCode.Redirect, cancelResp.StatusCode);

        using (var scope2 = _factory.Services.CreateScope())
        {
            var db2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cancelled = await db2.Shipments
                .Include(s => s.StatusHistories)
                .FirstAsync(s => s.Id == shipmentId);
            Assert.Equal(ShipmentStatus.Cancelled, cancelled.Status);
            Assert.Equal(2, cancelled.StatusHistories.Count);
        }
    }

    [Fact]
    public async Task Shipper_CreateShipment_Rejects_InvalidDates_Or_MissingRequiredFields()
    {
        var shipper = await RegisterShipperAsync("p6_invalid");
        var pickup = DateTime.Now.AddDays(2);
        var invalidDelivery = DateTime.Now.AddDays(1); // Trước thời gian lấy hàng

        var respMissingCargo = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "2.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Kho Long Biên",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Hải Phòng",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = deliveryValidOrInvalid(pickup).ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "3000000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "2.0"
            });

        Assert.Equal(HttpStatusCode.OK, respMissingCargo.StatusCode);
        var missingHtml = WebUtility.HtmlDecode(await respMissingCargo.Content.ReadAsStringAsync());
        Assert.Contains("Vui lòng nhập tên hàng hóa", missingHtml);

        var respBadDate = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Hàng điện tử",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "2.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Kho Long Biên",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Hải Phòng",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = invalidDelivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "3000000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "2.0"
            });

        Assert.Equal(HttpStatusCode.OK, respBadDate.StatusCode);
        var badDateHtml = WebUtility.HtmlDecode(await respBadDate.Content.ReadAsStringAsync());
        Assert.Contains("Thời gian giao dự kiến phải sau thời gian lấy hàng", badDateHtml);

        static DateTime deliveryValidOrInvalid(DateTime p) => p.AddHours(12);
    }

    [Fact]
    public async Task Shipper_CreateAndEdit_WithCoordinates_SavesPrecisionAndRendersMapAndGoogleLinks()
    {
        var shipper = await RegisterShipperAsync("p6_coords_ok");
        var pickup = DateTime.Now.AddDays(1);
        var delivery = DateTime.Now.AddDays(2);

        var createResp = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Thiết bị y tế có định vị",
                ["CargoType"] = "Máy móc & Thiết bị công nghiệp",
                ["WeightTons"] = "3.5",
                ["PickupProvince"] = "TP. Hồ Chí Minh",
                ["PickupAddress"] = "Quận 1, TP. Hồ Chí Minh",
                ["PickupLatitude"] = "10.776889",
                ["PickupLongitude"] = "106.700806",
                ["DeliveryProvince"] = "Đà Nẵng",
                ["DeliveryAddress"] = "Quận Hải Châu, Đà Nẵng",
                ["DeliveryLatitude"] = "16.054407",
                ["DeliveryLongitude"] = "108.202167",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "8500000",
                ["RequiredVehicleTypeId"] = "1",
                ["RequiredBodyTypeId"] = "2",
                ["MinPayloadTons"] = "5.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);
        var location = createResp.Headers.Location?.ToString() ?? string.Empty;
        var shipmentId = int.Parse(location.Split('/').Last());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.Shipments.AsNoTracking().FirstAsync(s => s.Id == shipmentId);
            Assert.Equal(10.776889m, saved.PickupLatitude);
            Assert.Equal(106.700806m, saved.PickupLongitude);
            Assert.Equal(16.054407m, saved.DeliveryLatitude);
            Assert.Equal(108.202167m, saved.DeliveryLongitude);
        }

        var detailsResp = await shipper.GetAsync($"/Shipper/Shipments/Details/{shipmentId}");
        Assert.Equal(HttpStatusCode.OK, detailsResp.StatusCode);
        var detailsHtml = WebUtility.HtmlDecode(await detailsResp.Content.ReadAsStringAsync());
        Assert.Contains("data-tl-route-map", detailsHtml);
        Assert.Contains("destination=10.776889,106.700806", detailsHtml);
        Assert.Contains("https://www.google.com/maps/dir/?api=1", detailsHtml);

        var editResp = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            $"/Shipper/Shipments/Edit/{shipmentId}",
            $"/Shipper/Shipments/Edit/{shipmentId}",
            new()
            {
                ["CargoName"] = "Thiết bị y tế có định vị",
                ["CargoType"] = "Máy móc & Thiết bị công nghiệp",
                ["WeightTons"] = "3.5",
                ["PickupProvince"] = "TP. Hồ Chí Minh",
                ["PickupAddress"] = "Quận 10, TP. Hồ Chí Minh",
                ["PickupLatitude"] = "10.762622",
                ["PickupLongitude"] = "106.660172",
                ["DeliveryProvince"] = "Đà Nẵng",
                ["DeliveryAddress"] = "Quận Hải Châu, Đà Nẵng",
                ["DeliveryLatitude"] = "16.054407",
                ["DeliveryLongitude"] = "108.202167",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "8500000",
                ["RequiredVehicleTypeId"] = "1",
                ["RequiredBodyTypeId"] = "2",
                ["MinPayloadTons"] = "5.0"
            });
        Assert.Equal(HttpStatusCode.Redirect, editResp.StatusCode);

        using (var scope2 = _factory.Services.CreateScope())
        {
            var db2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var updated = await db2.Shipments.AsNoTracking().FirstAsync(s => s.Id == shipmentId);
            Assert.Equal(10.762622m, updated.PickupLatitude);
            Assert.Equal(106.660172m, updated.PickupLongitude);
        }
    }

    [Fact]
    public async Task Shipper_CreateShipment_Rejects_InvalidOrPartialCoordinates()
    {
        var shipper = await RegisterShipperAsync("p6_coords_bad");
        var pickup = DateTime.Now.AddDays(1);
        var delivery = DateTime.Now.AddDays(2);

        var respOutOfRange = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Lô hàng tọa độ sai",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "2.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Kho Gia Lâm",
                ["PickupLatitude"] = "120",
                ["PickupLongitude"] = "105.8542",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Chùa Vẽ",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "3000000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "2.0"
            });

        Assert.Equal(HttpStatusCode.OK, respOutOfRange.StatusCode);
        var htmlOutOfRange = WebUtility.HtmlDecode(await respOutOfRange.Content.ReadAsStringAsync());
        Assert.Contains("Vĩ độ điểm lấy hàng phải nằm trong khoảng -90 đến 90", htmlOutOfRange);

        var respPartial = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Lô hàng thiếu kinh độ",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "2.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Kho Gia Lâm",
                ["PickupLatitude"] = "21.0285",
                ["PickupLongitude"] = "",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Chùa Vẽ",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "3000000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "2.0"
            });

        Assert.Equal(HttpStatusCode.OK, respPartial.StatusCode);
        var htmlPartial = WebUtility.HtmlDecode(await respPartial.Content.ReadAsStringAsync());
        Assert.Contains("Tọa độ điểm lấy hàng phải có đủ cả Vĩ độ và Kinh độ", htmlPartial);
    }

    [Fact]
    public async Task Shipper_CreateAndEdit_SavesAndClears_RoadDistance_And_MapRouteValidatesCoords()
    {
        var shipper = await RegisterShipperAsync("p6_osrm_dist");
        var pickup = DateTime.Now.AddDays(1);
        var delivery = DateTime.Now.AddDays(2);

        // 1. Tạo chuyến kèm quãng đường & thời gian OSRM đã tính sẵn từ form
        var createResp = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Hàng Hà Nội - Hải Phòng OSRM",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "4.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Hoàn Kiếm, Hà Nội",
                ["PickupLatitude"] = "21.028279",
                ["PickupLongitude"] = "105.853881",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Hải Phòng",
                ["DeliveryLatitude"] = "20.844912",
                ["DeliveryLongitude"] = "106.688084",
                ["EstimatedDistanceKm"] = "110.6",
                ["EstimatedDurationMinutes"] = "84",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "5200000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "5.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);
        var shipmentId = int.Parse((createResp.Headers.Location?.ToString() ?? string.Empty).Split('/').Last());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.Shipments.AsNoTracking().FirstAsync(s => s.Id == shipmentId);
            Assert.Equal(110.6m, saved.EstimatedDistanceKm);
            Assert.Equal(84, saved.EstimatedDurationMinutes);
        }

        var detailsResp = await shipper.GetAsync($"/Shipper/Shipments/Details/{shipmentId}");
        Assert.Equal(HttpStatusCode.OK, detailsResp.StatusCode);
        var detailsHtml = WebUtility.HtmlDecode(await detailsResp.Content.ReadAsStringAsync());
        Assert.Contains("110.6 km", detailsHtml);
        Assert.Contains("1 giờ 24 phút", detailsHtml);

        // 2. Sửa chuyến và bỏ tọa độ -> tự động xóa EstimatedDistanceKm và EstimatedDurationMinutes về null
        var editClearResp = await TestAntiForgeryHelper.PostFormAsync(
            shipper,
            $"/Shipper/Shipments/Edit/{shipmentId}",
            $"/Shipper/Shipments/Edit/{shipmentId}",
            new()
            {
                ["CargoName"] = "Hàng Hà Nội - Hải Phòng OSRM",
                ["CargoType"] = "Hàng tiêu dùng & FMCG",
                ["WeightTons"] = "4.0",
                ["PickupProvince"] = "Hà Nội",
                ["PickupAddress"] = "Hoàn Kiếm, Hà Nội",
                ["PickupLatitude"] = "",
                ["PickupLongitude"] = "",
                ["DeliveryProvince"] = "Hải Phòng",
                ["DeliveryAddress"] = "Cảng Hải Phòng",
                ["DeliveryLatitude"] = "",
                ["DeliveryLongitude"] = "",
                ["EstimatedDistanceKm"] = "110.6",
                ["EstimatedDurationMinutes"] = "84",
                ["PickupTime"] = pickup.ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = delivery.ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "5200000",
                ["RequiredVehicleTypeId"] = "1",
                ["MinPayloadTons"] = "5.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, editClearResp.StatusCode);
        using (var scope2 = _factory.Services.CreateScope())
        {
            var db2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cleared = await db2.Shipments.AsNoTracking().FirstAsync(s => s.Id == shipmentId);
            Assert.Null(cleared.EstimatedDistanceKm);
            Assert.Null(cleared.EstimatedDurationMinutes);
        }

        // 3. /Map/Route từ chối tọa độ ngoài phạm vi
        var badRouteResp = await shipper.GetAsync("/Map/Route?fromLat=120&fromLng=105.85&toLat=20.84&toLng=106.68");
        Assert.Equal(HttpStatusCode.BadRequest, badRouteResp.StatusCode);
    }
}
