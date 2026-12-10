using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckLink.Constants;

namespace TruckLink.Areas.Driver.Controllers;

/// <summary>
/// Trong mô hình Công ty vận tải (Model A), tài xế không tự nhận chuyến tự do trên sàn.
/// Điều phối viên giao chuyến trực tiếp tại mục Lệnh điều xe của tôi.
/// </summary>
[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class MarketplaceController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        TempData["WarningMessage"] = "Hệ thống vận hành theo mô hình Đội xe công ty. Các chuyến hàng sẽ được Điều phối viên giao trực tiếp tại mục Lệnh điều xe.";
        return RedirectToAction("Index", "Trips", new { area = AppRoles.Driver });
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        TempData["WarningMessage"] = "Hệ thống vận hành theo mô hình Đội xe công ty. Vui lòng xem các chuyến được giao tại Lệnh điều xe.";
        return RedirectToAction("Index", "Trips", new { area = AppRoles.Driver });
    }
}
