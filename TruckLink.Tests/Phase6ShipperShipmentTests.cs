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
}
