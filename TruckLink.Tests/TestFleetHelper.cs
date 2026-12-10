using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<TestWebApplicationFactory>
{
}

internal static class TestFleetHelper
{
    public static async Task<HttpClient> CreateLoggedInAdminAsync(TestWebApplicationFactory factory)
    {
        var adminClient = factory.CreateAutoClient();
        var resp = await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = TestWebApplicationFactory.TestAdminEmail,
            ["Password"] = TestWebApplicationFactory.TestAdminPassword
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return adminClient;
    }

    public static async Task<(Driver Driver, HttpClient Client)> CreateCompanyDriverAsync(
        TestWebApplicationFactory factory,
        string prefix,
        string licenseClass = "C",
        AccountVerificationStatus verificationStatus = AccountVerificationStatus.Verified,
        string depot = "TP. Hồ Chí Minh")
    {
        var email = $"{prefix}_{Guid.NewGuid():N}@trucklink.vn";
        const string password = "DriverPass123";
        int driverId;

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = $"Tài xế {prefix}",
                PhoneNumber = $"090{Random.Shared.Next(1000000, 9999999)}",
                Address = $"Bãi xe {depot}",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var res = await userManager.CreateAsync(user, password);
            Assert.True(res.Succeeded, string.Join("; ", res.Errors.Select(e => e.Description)));
            await userManager.AddToRoleAsync(user, AppRoles.Driver);

            var driver = new Driver
            {
                UserId = user.Id,
                EmployeeCode = $"T{Guid.NewGuid().ToString("N")[..7].ToUpperInvariant()}",
                LicenseNumber = $"GPLX-{Random.Shared.Next(100000, 999999)}",
                LicenseClass = licenseClass,
                LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(2)),
                BaseDepot = depot,
                VerificationStatus = verificationStatus,
                AvailabilityStatus = DriverAvailabilityStatus.Available,
                CreatedAt = DateTime.UtcNow
            };
            db.Drivers.Add(driver);
            await db.SaveChangesAsync();
            driverId = driver.Id;
        }

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var loaded = verifyDb.Drivers.First(d => d.Id == driverId);
        // Nạp User để trả về tiện dùng
        loaded.User = verifyDb.Users.First(u => u.Id == loaded.UserId);

        var client = factory.CreateAutoClient();
        var loginResp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = password
        });
        Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);
        return (loaded, client);
    }

    public static async Task<(ApplicationUser User, HttpClient Client)> CreateDispatcherAsync(TestWebApplicationFactory factory)
    {
        var email = $"disp_{Guid.NewGuid():N}@trucklink.vn";
        const string password = "DispatchPass123";
        ApplicationUser user;

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Điều Phối Viên Test",
                PhoneNumber = "0909888777",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            var res = await userManager.CreateAsync(user, password);
            Assert.True(res.Succeeded);
            await userManager.AddToRoleAsync(user, AppRoles.Dispatcher);
        }

        var client = factory.CreateAutoClient();
        var loginResp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = password
        });
        Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);
        Assert.Equal("/Admin", loginResp.Headers.Location?.OriginalString);
        return (user, client);
    }

    public static async Task<HttpClient> RegisterShipperAsync(TestWebApplicationFactory factory, string prefix)
    {
        var client = factory.CreateAutoClient();
        var email = $"{prefix}_{Guid.NewGuid():N}@trucklink.vn";
        var resp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = $"Khách hàng {prefix}",
            ["PhoneNumber"] = "0912345678",
            ["Email"] = email,
            ["Address"] = "TP. Hồ Chí Minh",
            ["Password"] = "ShipperPass123",
            ["ConfirmPassword"] = "ShipperPass123"
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }
}
