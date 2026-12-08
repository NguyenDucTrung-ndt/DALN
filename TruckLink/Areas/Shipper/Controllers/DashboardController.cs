using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckLink.Constants;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
