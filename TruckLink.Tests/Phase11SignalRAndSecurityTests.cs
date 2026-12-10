using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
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
    public async Task CreateShipment_Notifies_DispatchersAndAdmins()
    {
        var shipperClient = await TestFleetHelper.RegisterShipperAsync(_factory, "p11_shp");
        var (dispatcherUser, _) = await TestFleetHelper.CreateDispatcherAsync(_factory);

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
                ["RequiredBodyTypeId"] = "4",
                ["MinPayloadTons"] = "5.0"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.True(await verifyDb.Notifications.AnyAsync(n =>
            n.UserId == dispatcherUser.Id && n.Type == NotificationType.NewShipment));
    }

    [Fact]
    public async Task SignalRNegotiate_RequiresAuth_And_CsrfBlocksMissingToken()
    {
        var anonClient = _factory.CreateAutoClient();

        var anonNegotiate = await anonClient.PostAsync("/hubs/trucklink/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.Redirect, anonNegotiate.StatusCode);
        Assert.Contains("/Account/Login", anonNegotiate.Headers.Location?.ToString() ?? string.Empty);

        var csrfMissing = await anonClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "anyone@trucklink.vn",
            ["Password"] = "AnyPass123"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, csrfMissing.StatusCode);

        var authClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var authNegotiate = await authClient.PostAsync("/hubs/trucklink/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.OK, authNegotiate.StatusCode);
        var json = await authNegotiate.Content.ReadAsStringAsync();
        Assert.Contains("connectionToken", json);
    }
}
