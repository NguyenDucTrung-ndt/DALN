using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class ComplaintsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IShipmentLifecycleService _lifecycleService;

    public ComplaintsController(ApplicationDbContext dbContext, IShipmentLifecycleService lifecycleService)
    {
        _dbContext = dbContext;
        _lifecycleService = lifecycleService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var complaints = await _dbContext.Complaints
            .AsNoTracking()
            .Include(c => c.Shipment)
            .Where(c => c.ReporterUserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(complaints);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int shipmentId,
        ComplaintCategory category,
        string title,
        string description,
        IFormFile? evidenceImage)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _lifecycleService.ReportDisputeAsync(shipmentId, userId, category, title, description, evidenceImage);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction("Details", "Shipments", new { area = AppRoles.Shipper, id = shipmentId });
    }
}
