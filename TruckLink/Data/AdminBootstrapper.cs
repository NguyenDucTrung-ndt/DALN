using Microsoft.AspNetCore.Identity;
using TruckLink.Constants;
using TruckLink.Models.Entities;

namespace TruckLink.Data;

/// <summary>
/// Cơ chế khởi tạo tài khoản Quản trị viên an toàn từ cấu hình bảo mật (User Secrets / Biến môi trường).
/// Không bao giờ lưu mật khẩu Admin mặc định trong mã nguồn.
/// </summary>
public static class AdminBootstrapper
{
    public static async Task EnsureAdminAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminBootstrapper");
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in new[] { AppRoles.Driver, AppRoles.Shipper, AppRoles.Admin, AppRoles.Dispatcher })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var adminEmail = configuration["AdminSeed:Email"];
        var adminPassword = configuration["AdminSeed:Password"];
        var adminFullName = configuration["AdminSeed:FullName"] ?? "Quản trị viên TruckLink";

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogInformation("AdminSeed chưa được cấu hình trong môi trường hiện tại; bỏ qua bước tạo Admin tự động.");
            return;
        }

        var existingAdmins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
        if (existingAdmins.Count > 0)
        {
            return;
        }

        var existingByEmail = await userManager.FindByEmailAsync(adminEmail);
        if (existingByEmail != null)
        {
            if (!await userManager.IsInRoleAsync(existingByEmail, AppRoles.Admin))
            {
                await userManager.AddToRoleAsync(existingByEmail, AppRoles.Admin);
            }
            return;
        }

        var adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = adminFullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(adminUser, adminPassword);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
            logger.LogInformation("Đã khởi tạo tài khoản Admin từ cấu hình bảo mật.");
        }
        else
        {
            logger.LogWarning("Không thể tạo tài khoản Admin: {Errors}",
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
        }
    }
}
