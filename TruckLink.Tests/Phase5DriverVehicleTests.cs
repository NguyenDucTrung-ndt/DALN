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
        // Chữ ký magic bytes PNG hợp lệ
        byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        var content = new ByteArrayContent(pngHeader);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        return content;
    }

    private async Task<HttpClient> RegisterDriverAsync(string prefix)
    {
        var client = _factory.CreateAutoClient();
        var email = $"{prefix}_{Guid.NewGuid():N}@trucklink.vn";
        var resp = await TestAntiForgeryHelper.PostFormAsync(client, "/Account/Register", "/Account/Register", new()
        {
            ["SelectedRole"] = "Driver",
            ["FullName"] = $"Tài xế {prefix}",
            ["PhoneNumber"] = "0905556667",
            ["Email"] = email,
            ["Password"] = "DriverPass123",
            ["ConfirmPassword"] = "DriverPass123"
        });
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }

    [Fact]
    public async Task Driver_CanUpdateProfile_UploadDocument_And_AddMultipleVehicles()
    {
        var driverClient = await RegisterDriverAsync("p5_multi");

        // 1. Cập nhật hồ sơ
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

        // 2. Tải lên giấy tờ GPLX bảo mật
        var docToken = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, "/Driver/Profile");
        using var docForm = new MultipartFormDataContent
        {
            { new StringContent(docToken), "__RequestVerificationToken" },
            { new StringContent(((byte)DocumentType.DriverLicense).ToString()), "documentType" },
            { CreateFakePngContent(), "documentFile", "gplx.png" }
        };
        var docResp = await driverClient.PostAsync("/Driver/Profile/UploadDocument", docForm);
        Assert.Equal(HttpStatusCode.Redirect, docResp.StatusCode);

        // 3. Thêm xe tải 5 tấn mui bạt
        var plate1 = $"51C{Random.Shared.Next(10000, 99999)}";
        var vToken1 = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, "/Driver/Vehicles/Create");
        using var vForm1 = new MultipartFormDataContent
        {
            { new StringContent(vToken1), "__RequestVerificationToken" },
            { new StringContent(plate1), "LicensePlate" },
            { new StringContent("1"), "VehicleTypeId" }, // Xe tải
            { new StringContent("1"), "BodyTypeId" },    // Mui bạt
            { new StringContent("4"), "LoadCapacityId" }, // 5 tấn
            { new StringContent("5.0"), "PayloadCapacityTons" },
            { new StringContent("6.2"), "LengthMeters" },
            { new StringContent("2.1"), "WidthMeters" },
            { new StringContent("2.2"), "HeightMeters" },
            { CreateFakePngContent(), "RegistrationCertFile", "dangky1.png" },
            { CreateFakePngContent(), "InspectionCertFile", "dangkiem1.png" }
        };
        var vResp1 = await driverClient.PostAsync("/Driver/Vehicles/Create", vForm1);
        Assert.Equal(HttpStatusCode.Redirect, vResp1.StatusCode);

        // 4. Thêm xe container 40 feet cho cùng một tài xế
        var plate2 = $"51R{Random.Shared.Next(10000, 99999)}";
        var vToken2 = await TestAntiForgeryHelper.ExtractTokenAsync(driverClient, "/Driver/Vehicles/Create");
        using var vForm2 = new MultipartFormDataContent
        {
            { new StringContent(vToken2), "__RequestVerificationToken" },
            { new StringContent(plate2), "LicensePlate" },
            { new StringContent("3"), "VehicleTypeId" }, // Xe container
            { new StringContent("8"), "BodyTypeId" },    // Sơ-mi rơ-moóc Container
            { new StringContent("9"), "LoadCapacityId" }, // 30 tấn
            { new StringContent("30"), "PayloadCapacityTons" },
            { new StringContent("40"), "ContainerSizeFeet" }
        };
        var vResp2 = await driverClient.PostAsync("/Driver/Vehicles/Create", vForm2);
        Assert.Equal(HttpStatusCode.Redirect, vResp2.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var v1 = await db.Vehicles.FirstOrDefaultAsync(v => v.LicensePlate == plate1);
        var v2 = await db.Vehicles.FirstOrDefaultAsync(v => v.LicensePlate == plate2);
        Assert.NotNull(v1);
        Assert.NotNull(v2);
        Assert.Equal(v1!.DriverId, v2!.DriverId);
        Assert.Equal(40, v2.ContainerSizeFeet);
        Assert.Equal(VehicleVerificationStatus.Pending, v1.VerificationStatus);
    }

    [Fact]
    public async Task OtherDriver_CannotAccess_OrModify_AnotherDriversVehicle_OrDocuments()
    {
        var driverA = await RegisterDriverAsync("p5_ownerA");
        var driverB = await RegisterDriverAsync("p5_otherB");

        var plate = $"29C{Random.Shared.Next(10000, 99999)}";
        var token = await TestAntiForgeryHelper.ExtractTokenAsync(driverA, "/Driver/Vehicles/Create");
        using var form = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(plate), "LicensePlate" },
            { new StringContent("1"), "VehicleTypeId" },
            { new StringContent("2"), "BodyTypeId" },
            { new StringContent("5"), "PayloadCapacityTons" },
            { CreateFakePngContent(), "RegistrationCertFile", "reg.png" }
        };
        await driverA.PostAsync("/Driver/Vehicles/Create", form);

        int vehicleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var vehicle = await db.Vehicles.FirstAsync(v => v.LicensePlate == plate);
            vehicleId = vehicle.Id;
        }

        // Driver B cố gắng xem Details, mở Edit, xóa xe hoặc xem giấy đăng ký của Driver A
        var detailsResp = await driverB.GetAsync($"/Driver/Vehicles/Details/{vehicleId}");
        Assert.Equal(HttpStatusCode.Redirect, detailsResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", detailsResp.Headers.Location?.ToString() ?? string.Empty);

        var editGetResp = await driverB.GetAsync($"/Driver/Vehicles/Edit/{vehicleId}");
        Assert.Equal(HttpStatusCode.Redirect, editGetResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", editGetResp.Headers.Location?.ToString() ?? string.Empty);

        var certResp = await driverB.GetAsync($"/Files/VehicleCert?vehicleId={vehicleId}&certType=registration");
        Assert.Equal(HttpStatusCode.Redirect, certResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", certResp.Headers.Location?.ToString() ?? string.Empty);

        var deleteResp = await TestAntiForgeryHelper.PostFormAsync(
            driverB,
            "/Driver/Vehicles",
            $"/Driver/Vehicles/Delete/{vehicleId}",
            new());
        Assert.Equal(HttpStatusCode.Redirect, deleteResp.StatusCode);
        Assert.Contains("/Account/AccessDenied", deleteResp.Headers.Location?.ToString() ?? string.Empty);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stillExists = await verifyDb.Vehicles.AnyAsync(v => v.Id == vehicleId && !v.IsDeleted);
        Assert.True(stillExists);
    }
}
