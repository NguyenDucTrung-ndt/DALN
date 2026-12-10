using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase4AuthTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase4AuthTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicRegister_AllowsShipper_And_RejectsDriverOrAdminOrDispatcher()
    {
        var client = _factory.CreateAutoClient();

        // 1. Shipper tự đăng ký thành công
        var shipperEmail = $"shipper_{Guid.NewGuid():N}@trucklink.vn";
        var shipperResp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Công ty Vận tải Minh Anh",
            ["PhoneNumber"] = "0912345678",
            ["Email"] = shipperEmail,
            ["Address"] = "123 Quốc lộ 1A, TP. Hồ Chí Minh",
            ["Password"] = "Shipper@123",
            ["ConfirmPassword"] = "Shipper@123"
        });
        Assert.Equal(HttpStatusCode.Redirect, shipperResp.StatusCode);
        Assert.Equal("/Shipper", shipperResp.Headers.Location?.OriginalString);

        // 2. Tài xế hoặc Admin không thể tự đăng ký qua cổng công khai
        var anonClient = _factory.CreateAutoClient();
        foreach (var forbiddenRole in new[] { "Driver", "Admin", "Dispatcher" })
        {
            var blockedResp = await TestAntiForgeryHelper.PostFormAsync(anonClient, "/Account/Register", "/Account/Register", new()
            {
                ["SelectedRole"] = forbiddenRole,
                ["FullName"] = "Self Reg Attempt",
                ["PhoneNumber"] = "0999888777",
                ["Email"] = $"blocked_{forbiddenRole}_{Guid.NewGuid():N}@trucklink.vn",
                ["Address"] = "Hà Nội",
                ["Password"] = "Blocked@123",
                ["ConfirmPassword"] = "Blocked@123"
            });

            Assert.Equal(HttpStatusCode.OK, blockedResp.StatusCode);
            var html = WebUtility.HtmlDecode(await blockedResp.Content.ReadAsStringAsync());
            Assert.Contains("Cổng đăng ký công khai chỉ", html);
        }
    }

    [Fact]
    public async Task Admin_CreatesEmployeeDriver_And_LoginLogout_Works()
    {
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var email = $"emp_drv_{Guid.NewGuid():N}@trucklink.vn";

        var createResp = await TestAntiForgeryHelper.PostFormAsync(
            adminClient,
            "/Admin/Drivers/Create",
            "/Admin/Drivers/Create",
            new()
            {
                ["FullName"] = "Nguyễn Văn Hùng",
                ["Email"] = email,
                ["PhoneNumber"] = "0908887776",
                ["Password"] = "ValidPass123",
                ["LicenseNumber"] = "GPLX-C-9988",
                ["LicenseClass"] = "C",
                ["LicenseExpiryDate"] = DateOnly.FromDateTime(DateTime.Today.AddYears(2)).ToString("yyyy-MM-dd"),
                ["BaseDepot"] = "TP. Hồ Chí Minh",
                ["BaseSalary"] = "10500000",
                ["TripAllowanceRate"] = "400000"
            });

        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var driver = await db.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.User.Email == email);
            Assert.NotNull(driver);
            Assert.Equal(AccountVerificationStatus.Verified, driver!.VerificationStatus);
            Assert.StartsWith("TX-", driver.EmployeeCode);
        }

        // Đăng nhập sai mật khẩu
        var drvClient = _factory.CreateAutoClient();
        var badLogin = await TestAntiForgeryHelper.PostFormAsync(drvClient, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = "WrongPassword999"
        });
        Assert.Equal(HttpStatusCode.OK, badLogin.StatusCode);
        var badHtml = WebUtility.HtmlDecode(await badLogin.Content.ReadAsStringAsync());
        Assert.Contains("Email hoặc mật khẩu không chính xác", badHtml);

        // Đăng nhập đúng -> Driver Dashboard
        var goodLogin = await TestAntiForgeryHelper.PostFormAsync(drvClient, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = "ValidPass123"
        });
        Assert.Equal(HttpStatusCode.Redirect, goodLogin.StatusCode);
        Assert.Equal("/Driver", goodLogin.Headers.Location?.OriginalString);

        // Đăng xuất -> chặn vào Dashboard
        var logoutResp = await TestAntiForgeryHelper.PostFormAsync(drvClient, "/Driver/Dashboard", "/Account/Logout", new());
        Assert.Equal(HttpStatusCode.Redirect, logoutResp.StatusCode);

        var afterLogout = await drvClient.GetAsync("/Driver/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.Contains("/Account/Login", afterLogout.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task RoleAuthorization_Blocks_CrossRoleAccess_And_Allows_Dispatcher()
    {
        var (_, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p4_rbac");

        var driverToAdmin = await driverClient.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, driverToAdmin.StatusCode);
        Assert.Contains("/Account/AccessDenied", driverToAdmin.Headers.Location?.ToString() ?? string.Empty);

        var driverToShipper = await driverClient.GetAsync("/Shipper/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, driverToShipper.StatusCode);
        Assert.Contains("/Account/AccessDenied", driverToShipper.Headers.Location?.ToString() ?? string.Empty);

        var (_, dispatcherClient) = await TestFleetHelper.CreateDispatcherAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await dispatcherClient.GetAsync("/Admin/Dispatch")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await dispatcherClient.GetAsync("/Admin/Maintenance")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await dispatcherClient.GetAsync("/Admin/Finance")).StatusCode);

        // Dispatcher bị chặn khỏi AuditLogs và VehicleCatalog (chỉ Admin)
        var dispToAudit = await dispatcherClient.GetAsync("/Admin/AuditLogs");
        Assert.Equal(HttpStatusCode.Redirect, dispToAudit.StatusCode);
        Assert.Contains("/Account/AccessDenied", dispToAudit.Headers.Location?.ToString() ?? string.Empty);
    }
}
