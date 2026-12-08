using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;

namespace TruckLink.Tests;

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<TestWebApplicationFactory>
{
}

[Collection("Database")]
public class Phase4AuthTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase4AuthTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Driver_Succeeds_And_CreatesDriverProfile_WithPendingStatus()
    {
        var client = _factory.CreateAutoClient();
        var email = $"driver_{Guid.NewGuid():N}@trucklink.vn";

        var response = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = "Nguyễn Văn Tài Xế",
            ["PhoneNumber"] = "0901234567",
            ["Email"] = email,
            ["Password"] = "Driver@123",
            ["ConfirmPassword"] = "Driver@123"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Driver", response.Headers.Location?.OriginalString);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var driver = await db.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.User.Email == email);
        Assert.NotNull(driver);
        Assert.Equal(TruckLink.Models.Enums.AccountVerificationStatus.Pending, driver!.VerificationStatus);
    }

    [Fact]
    public async Task Register_Shipper_Succeeds_And_CreatesShipperProfile()
    {
        var client = _factory.CreateAutoClient();
        var email = $"shipper_{Guid.NewGuid():N}@trucklink.vn";

        var response = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register?role=Shipper", "/Account/Register", new()
        {
            ["SelectedRole"] = "Shipper",
            ["FullName"] = "Công ty Vận tải Minh Anh",
            ["PhoneNumber"] = "0912345678",
            ["Email"] = email,
            ["Address"] = "123 Quốc lộ 1A, TP. Hồ Chí Minh",
            ["Password"] = "Shipper@123",
            ["ConfirmPassword"] = "Shipper@123"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Shipper", response.Headers.Location?.OriginalString);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var shipper = await db.Shippers.Include(s => s.User).FirstOrDefaultAsync(s => s.User.Email == email);
        Assert.NotNull(shipper);
        Assert.Equal("123 Quốc lộ 1A, TP. Hồ Chí Minh", shipper!.BusinessAddress);
    }

    [Fact]
    public async Task Register_AdminRoleAttempt_IsRejected()
    {
        var client = _factory.CreateAutoClient();
        var email = $"fakeadmin_{Guid.NewGuid():N}@trucklink.vn";

        var response = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Admin",
            ["FullName"] = "Hacker",
            ["PhoneNumber"] = "0999888777",
            ["Email"] = email,
            ["Password"] = "Hacker@123",
            ["ConfirmPassword"] = "Hacker@123"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("chỉ hỗ trợ Tài xế hoặc Chủ hàng", html);
    }

    [Fact]
    public async Task Login_WithValidAndInvalidCredentials_Works_And_Logout_ClearsSession()
    {
        var client = _factory.CreateAutoClient();
        var email = $"auth_{Guid.NewGuid():N}@trucklink.vn";

        // Đăng ký Driver (tự động đăng nhập)
        var regResp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = "Tài xế Kiểm thử",
            ["PhoneNumber"] = "0908887776",
            ["Email"] = email,
            ["Password"] = "ValidPass123",
            ["ConfirmPassword"] = "ValidPass123"
        });
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

        // Đăng xuất (lấy token từ Dashboard)
        var logoutResp = await TestAntiForgeryHelper.PostFormAsync(client, "/Driver/Dashboard", "/Account/Logout", new());
        Assert.Equal(HttpStatusCode.Redirect, logoutResp.StatusCode);

        // Truy cập lại Dashboard sau đăng xuất -> chuyển về Login
        var afterLogout = await client.GetAsync("/Driver/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.Contains("/Account/Login", afterLogout.Headers.Location?.ToString() ?? string.Empty);

        // Đăng nhập sai mật khẩu
        var badLogin = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = "WrongPassword999"
        });
        Assert.Equal(HttpStatusCode.OK, badLogin.StatusCode);
        var badHtml = WebUtility.HtmlDecode(await badLogin.Content.ReadAsStringAsync());
        Assert.Contains("Email hoặc mật khẩu không chính xác", badHtml);

        // Đăng nhập đúng mật khẩu
        var goodLogin = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = "ValidPass123",
            ["RememberMe"] = "true"
        });
        Assert.Equal(HttpStatusCode.Redirect, goodLogin.StatusCode);
        Assert.Equal("/Driver", goodLogin.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task RoleAuthorization_Blocks_CrossRoleAccess_And_Allows_OwnRole()
    {
        // 1. Driver không truy cập được Admin hoặc Shipper
        var driverClient = _factory.CreateAutoClient();
        await TestAntiForgeryHelper.PostFormAsync(driverClient, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = "Driver RBAC",
            ["PhoneNumber"] = "0901112223",
            ["Email"] = $"rbac_d_{Guid.NewGuid():N}@trucklink.vn",
            ["Password"] = "RbacPass123",
            ["ConfirmPassword"] = "RbacPass123"
        });

        var driverToAdmin = await driverClient.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, driverToAdmin.StatusCode);
        Assert.Contains("/Account/AccessDenied", driverToAdmin.Headers.Location?.ToString() ?? string.Empty);

        var driverToShipper = await driverClient.GetAsync("/Shipper/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, driverToShipper.StatusCode);
        Assert.Contains("/Account/AccessDenied", driverToShipper.Headers.Location?.ToString() ?? string.Empty);

        // 2. Admin đăng nhập từ AdminSeed truy cập được Admin/Dashboard nhưng không vào Driver/Dashboard
        var adminClient = _factory.CreateAutoClient();
        var adminLogin = await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Account/Login", "/Account/Login", new()
        {
            ["Email"] = TestWebApplicationFactory.TestAdminEmail,
            ["Password"] = TestWebApplicationFactory.TestAdminPassword
        });
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);
        Assert.Equal("/Admin", adminLogin.Headers.Location?.OriginalString);

        var adminDash = await adminClient.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.OK, adminDash.StatusCode);

        var adminToDriver = await adminClient.GetAsync("/Driver/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, adminToDriver.StatusCode);
        Assert.Contains("/Account/AccessDenied", adminToDriver.Headers.Location?.ToString() ?? string.Empty);
    }
}
