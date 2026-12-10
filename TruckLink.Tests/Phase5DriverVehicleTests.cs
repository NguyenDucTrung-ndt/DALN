using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Tests;

[Collection("Database")]
public class Phase5DriverVehicleTests
{
    private readonly TestWebApplicationFactory _factory;

    public Phase5DriverVehicleTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static ByteArrayContent CreateFakePngContent()
    {
        byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        var content = new ByteArrayContent(pngHeader);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        return content;
    }

    [Fact]
    public async Task Admin_CreatesCompanyTrucks_DriverUpdatesProfile_And_DriverCannotCreateOrDeleteCompanyTrucks()
    {
        var adminClient = await TestFleetHelper.CreateLoggedInAdminAsync(_factory);
        var (driver, driverClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p5_drv", "FC");

        // 1. Tài xế cập nhật hồ sơ & tải giấy tờ
        var profileToken = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, "/Driver/Profile");
        using var profileForm = new MultipartFormDataContent
        {
            { new StringContent(profileToken), "__RequestVerificationToken" },
            { new StringContent("Nguyễn Văn Bình"), "FullName" },
            { new StringContent("0909998881"), "PhoneNumber" },
            { new StringContent("Quận 7, TP. Hồ Chí Minh"), "Address" },
            { new StringContent("079095001234"), "IdentityNumber" },
            { new StringContent("790123456789"), "LicenseNumber" },
            { new StringContent("FC"), "LicenseClass" },
            { new StringContent("8"), "YearsOfExperience" }
        };
        var profileResp = await driverClient.PostAsync("/Driver/Profile/Edit", profileForm);
        Assert.Equal(HttpStatusCode.Redirect, profileResp.StatusCode);

        var docToken = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, "/Driver/Profile");
        using var docForm = new MultipartFormDataContent
        {
            { new StringContent(docToken), "__RequestVerificationToken" },
            { new StringContent(((byte)DocumentType.DriverLicense).ToString()), "documentType" },
            { CreateFakePngContent(), "documentFile", "gplx.png" }
        };
        var docResp = await driverClient.PostAsync("/Driver/Profile/UploadDocument", docForm);
        Assert.Equal(HttpStatusCode.Redirect, docResp.StatusCode);

        // 2. Tài xế KHÔNG thể tự tạo/sửa/xóa xe công ty (403 -> Redirect AccessDenied)
        var drvCreateGet = await driverClient.GetAsync("/Driver/Vehicles/Create");
        Assert.Equal(HttpStatusCode.Redirect, drvCreateGet.StatusCode);
        Assert.Contains("/Account/AccessDenied", drvCreateGet.Headers.Location?.ToString() ?? string.Empty);

        // 3. Admin tạo xe công ty gán cho tài xế + 1 xe dự phòng không gán tài xế cố định (DriverId = null)
        var plateAssigned = $"51C{Random.Shared.Next(10000, 99999)}";
        var resp1 = await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Vehicles/Create", "/Admin/Vehicles/Create", new()
        {
            ["LicensePlate"] = plateAssigned,
            ["VehicleTypeId"] = "1",
            ["BodyTypeId"] = "1",
            ["LoadCapacityId"] = "4",
            ["PayloadCapacityTons"] = "5.0",
            ["HomeDepot"] = "TP. Hồ Chí Minh",
            ["CurrentOdometerKm"] = "45000",
            ["OperationalStatus"] = "0",
            ["DriverId"] = driver.Id.ToString()
        });
        Assert.Equal(HttpStatusCode.Redirect, resp1.StatusCode);

        var platePool = $"51R{Random.Shared.Next(10000, 99999)}";
        var resp2 = await TestAntiForgeryHelper.PostFormAsync(adminClient, "/Admin/Vehicles/Create", "/Admin/Vehicles/Create", new()
        {
            ["LicensePlate"] = platePool,
            ["VehicleTypeId"] = "3",
            ["BodyTypeId"] = "8",
            ["LoadCapacityId"] = "9",
            ["PayloadCapacityTons"] = "30",
            ["ContainerSizeFeet"] = "40",
            ["HomeDepot"] = "TP. Hồ Chí Minh",
            ["CurrentOdometerKm"] = "12000",
            ["OperationalStatus"] = "0"
        });
        Assert.Equal(HttpStatusCode.Redirect, resp2.StatusCode);

        int assignedVehicleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var v1 = await db.Vehicles.FirstOrDefaultAsync(v => v.LicensePlate == plateAssigned);
            var v2 = await db.Vehicles.FirstOrDefaultAsync(v => v.LicensePlate == platePool);
            Assert.NotNull(v1);
            Assert.NotNull(v2);
            Assert.Equal(driver.Id, v1!.DriverId);
            Assert.Null(v2!.DriverId);
            Assert.Equal(40, v2.ContainerSizeFeet);
            Assert.Equal(VehicleVerificationStatus.Verified, v1.VerificationStatus);
            assignedVehicleId = v1.Id;
        }

        // 4. Tài xế xem được xe được giao và gửi báo cáo hỏng/bảo dưỡng
        var drvVehHtml = WebUtility.HtmlDecode(await driverClient.GetStringAsync("/Driver/Vehicles"));
        Assert.Contains(plateAssigned, drvVehHtml);

        var reportResp = await TestAntiForgeryHelper.PostFormAsync(
            driverClient,
            "/Driver/Vehicles",
            "/Driver/Vehicles/ReportMaintenance",
            new()
            {
                ["vehicleId"] = assignedVehicleId.ToString(),
                ["maintenanceType"] = "Thay lốp / Phanh",
                ["odometerKm"] = "45500",
                ["description"] = "Phanh sau có tiếng kêu nhẹ."
            });
        Assert.Equal(HttpStatusCode.Redirect, reportResp.StatusCode);

        // 5. Tài xế khác không thể xem chi tiết xe của người khác
        var (_, otherClient) = await TestFleetHelper.CreateCompanyDriverAsync(_factory, "p5_other", "C");
        var otherDetails = await otherClient.GetAsync($"/Driver/Vehicles/Details/{assignedVehicleId}");
        Assert.Equal(HttpStatusCode.Redirect, otherDetails.StatusCode);
        Assert.Contains("/Account/AccessDenied", otherDetails.Headers.Location?.ToString() ?? string.Empty);
    }
}
