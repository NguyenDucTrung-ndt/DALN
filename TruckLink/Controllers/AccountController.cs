using Microsoft.AspNetCore.Mvc;
using TruckLink.ViewModels;

namespace TruckLink.Controllers;

/// <summary>
/// Controller xử lý giao diện Đăng nhập và Đăng ký ở Giai đoạn 2.
/// Không thực hiện xác thực giả lập; nghiệp vụ Identity thật sẽ triển khai ở Giai đoạn 4.
/// </summary>
public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginUiViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginUiViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        TempData["AuthPhaseNotice"] = "Biểu mẫu đăng nhập hợp lệ ở mức giao diện (Giai đoạn 2). Nghiệp vụ xác thực tài khoản và phân quyền bằng ASP.NET Core Identity sẽ được kích hoạt ở Giai đoạn 4.";
        return View(model);
    }

    [HttpGet]
    public IActionResult Register(string? role)
    {
        var normalizedRole = string.Equals(role, "Shipper", StringComparison.OrdinalIgnoreCase)
            ? "Shipper"
            : "Driver";

        return View(new RegisterUiViewModel
        {
            SelectedRole = normalizedRole
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterUiViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var roleDisplay = model.SelectedRole == "Shipper" ? "Chủ hàng (Shipper)" : "Tài xế (Driver)";
        TempData["AuthPhaseNotice"] = $"Biểu mẫu đăng ký {roleDisplay} hợp lệ ở mức giao diện (Giai đoạn 2). Chức năng tạo tài khoản và lưu SQL Server sẽ được kích hoạt ở Giai đoạn 4.";
        return View(model);
    }
}
