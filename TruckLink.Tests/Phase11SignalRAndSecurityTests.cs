using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase11SignalRAndSecurityTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase11SignalRAndSecurityTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateShipment_NotifiesOnly_VerifiedMatchingDrivers()
    {
        var shipperEmail = $"p11_shp_{Guid.NewGuid():N}@trucklink.vn";
        var shipperClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(shipperClient, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Shipper SignalR",
            ["PhoneNumber"] = "0901444555",
            ["Email"] = shipperEmail,
            ["Address"] = "Hà Nội",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });

        var drvMatchEmail = $"p11_dm_{Guid.NewGuid():N}@trucklink.vn";
        var drvWrongEmail = $"p11_dw_{Guid.NewGuid():N}@trucklink.vn";
        var drvPendEmail = $"p11_dp_{Guid.NewGuid():N}@trucklink.vn";

        foreach (var email in new[] { drvMatchEmail, drvWrongEmail, drvPendEmail })
        {
            var c = _factory.CreateAutoClient();
            await TestAntiForgeryHelper.PostFormAsync(c, "/Account/Register", "/Account/Register", new()
            {
                ["SelectedRole"] = "Driver",
                ["FullName"] = "Driver P11",
                ["PhoneNumber"] = "0909333222",
                ["Email"] = email,
                ["Password"] = "DriverPass123",
                ["ConfirmPassword"] = "DriverPass123"
            });
        }

        string matchUserId;
        string wrongUserId;
        string pendUserId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var dMatch = await db.Drivers.Include(d => d.User).FirstAsync(d => d.User.Email == drvMatchEmail);
            var dWrong = await db.Drivers.Include(d => d.User).FirstAsync(d => d.User.Email == drvWrongEmail);
            var dPend = await db.Drivers.Include(d => d.User).FirstAsync(d => d.User.Email == drvPendEmail);

            dMatch.VerificationStatus = AccountVerificationStatus.Verified;
            dWrong.VerificationStatus = AccountVerificationStatus.Verified;
            // dPend giữ Pending

            db.Vehicles.AddRange(
                new Vehicle
                {
                    DriverId = dMatch.Id,
                    LicensePlate = $"51M{Random.Shared.Next(10000, 99999)}",
                    VehicleTypeId = 1, // Xe tải
                    BodyTypeId = 4,    // Đông lạnh
                    PayloadCapacityTons = 8.0m,
                    VerificationStatus = VehicleVerificationStatus.Verified,
                    IsAvailable = true
                },
                new Vehicle
                {
                    DriverId = dWrong.Id,
                    LicensePlate = $"51W{Random.Shared.Next(10000, 99999)}",
                    VehicleTypeId = 1,
                    BodyTypeId = 1, // Mui bạt (không phù hợp đông lạnh)
                    PayloadCapacityTons = 8.0m,
                    VerificationStatus = VehicleVerificationStatus.Verified,
                    IsAvailable = true
                },
                new Vehicle
                {
                    DriverId = dPend.Id,
                    LicensePlate = $"51P{Random.Shared.Next(10000, 99999)}",
                    VehicleTypeId = 1,
                    BodyTypeId = 4,
                    PayloadCapacityTons = 8.0m,
                    VerificationStatus = VehicleVerificationStatus.Verified,
                    IsAvailable = true
                });

            await db.SaveChangesAsync();
            matchUserId = dMatch.UserId;
            wrongUserId = dWrong.UserId;
            pendUserId = dPend.UserId;
        }

        var createResp = await TestAntiForgeryHelper.PostFormAsync(
            shipperClient,
            "/Shipper/Shipments/Create",
            "/Shipper/Shipments/Create",
            new()
            {
                ["CargoName"] = "Thực phẩm đông lạnh SignalR",
                ["CargoType"] = "Hàng đông lạnh & Thủy hải sản",
                ["WeightTons"] = "6.0",
                ["PickupProvince"] = "TP. Hồ Chí Minh",
                ["PickupAddress"] = "Bình Chánh",
                ["DeliveryProvince"] = "Cần Thơ",
                ["DeliveryAddress"] = "Ninh Kiều",
                ["PickupTime"] = DateTime.Now.AddDays(1).ToString("yyyy-MM-ddTHH:mm"),
                ["ExpectedDeliveryTime"] = DateTime.Now.AddDays(2).ToString("yyyy-MM-ddTHH:mm"),
                ["OfferedPrice"] = "9000000",
                ["RequiredVehicleTypeId"] = "1",
                ["RequiredBodyTypeId"] = "4", // Đông lạnh
                ["MinPayloadTons"] = "5.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.True(await verifyDb.Notifications.AnyAsync(n => n.UserId == matchUserId && n.Type == NotificationType.NewShipment));
        Assert.False(await verifyDb.Notifications.AnyAsync(n => n.UserId == wrongUserId && n.Type == NotificationType.NewShipment));
        Assert.False(await verifyDb.Notifications.AnyAsync(n => n.UserId == pendUserId && n.Type == NotificationType.NewShipment));
    }

    [Fact]
    public async Task SignalRNegotiate_RequiresAuth_And_CsrfBlocksMissingToken()
    {
        var anonClient = _factory.CreateAutoClient();

        // 1. SignalR negotiate không đăng nhập bị chặn
        var anonNegotiate = await anonClient.PostAsync("/hubs/trucklink/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.Redirect, anonNegotiate.StatusCode);
        Assert.Contains("/Account/Login", anonNegotiate.Headers.Location?.ToString() ?? string.Empty);

        // 2. CSRF bảo vệ khi thiếu token
        var csrfMissing = await anonClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "anyone@trucklink.vn",
            ["Password"] = "AnyPass123"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, csrfMissing.StatusCode);

        // 3. SignalR negotiate khi đã đăng nhập thành công
        var authClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(authClient, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = TestWebApplicationFactory.TestAdminEmail,
            ["Password"] = TestWebApplicationFactory.TestAdminPassword
        });

        var authNegotiate = await authClient.PostAsync("/hubs/trucklink/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.OK, authNegotiate.StatusCode);
        var json = await authNegotiate.Content.ReadAsStringAsync();
        Assert.Contains("connectionToken", json);
    }
}
