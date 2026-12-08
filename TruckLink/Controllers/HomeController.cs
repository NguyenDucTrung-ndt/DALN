using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TruckLink.Models;
using TruckLink.ViewModels;

namespace TruckLink.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact()
    {
        return View(new ContactFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Contact(ContactFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Giai đoạn 2: chỉ kiểm tra dữ liệu đầu vào ở mức giao diện, chưa lưu CSDL.
        _logger.LogInformation("Yêu cầu liên hệ hợp lệ từ biểu mẫu giao diện (chưa lưu DB ở Giai đoạn 2).");
        TempData["ContactSuccess"] = "Đã kiểm tra biểu mẫu liên hệ thành công. Chức năng lưu trữ và phản hồi tự động sẽ kết nối CSDL từ các giai đoạn tiếp theo.";
        return RedirectToAction(nameof(Contact));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
