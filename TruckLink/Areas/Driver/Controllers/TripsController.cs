using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Driver.Controllers;

[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class TripsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IBookingService _bookingService;
    private readonly IShipmentLifecycleService _lifecycleService;

    public TripsController(
        ApplicationDbContext dbContext,
        IBookingService bookingService,
        IShipmentLifecycleService lifecycleService)
    {
        _dbContext = dbContext;
        _bookingService = bookingService;
        _lifecycleService = lifecycleService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Shipment)
            .Include(b => b.Vehicle)
                .ThenInclude(v => v.VehicleType)
            .Where(b => b.DriverId == driver.Id)
            .OrderByDescending(b => b.BookedAt)
            .ToListAsync();

        return View(bookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int shipmentId, int vehicleId, string? rowVersionBase64)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        byte[]? rowVersion = null;
        if (!string.IsNullOrWhiteSpace(rowVersionBase64))
        {
            try
            {
                rowVersion = Convert.FromBase64String(rowVersionBase64);
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] = "Phiên dữ liệu chuyến hàng không hợp lệ. Vui lòng tải lại trang.";
                return RedirectToAction("Details", "Marketplace", new { area = AppRoles.Driver, id = shipmentId });
            }
        }

        var result = await _bookingService.AcceptShipmentAsync(shipmentId, vehicleId, userId, rowVersion);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction("Details", "Marketplace", new { area = AppRoles.Driver, id = shipmentId });
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = shipmentId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper)
                .ThenInclude(sh => sh.User)
            .Include(s => s.AssignedVehicle!)
                .ThenInclude(v => v.VehicleType)
            .Include(s => s.AssignedVehicle!)
                .ThenInclude(v => v.BodyType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt))
            .Include(s => s.Bookings.OrderByDescending(b => b.BookedAt))
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.AssignedDriverId != driver.Id && !shipment.Bookings.Any(b => b.DriverId == driver.Id))
        {
            return Forbid();
        }

        return View(shipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ShipmentStatus targetStatus, string? note, IFormFile? proofImage)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _lifecycleService.DriverAdvanceStatusAsync(id, userId, targetStatus, note, proofImage);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportIssue(
        int id,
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

        var result = await _lifecycleService.ReportDisputeAsync(id, userId, category, title, description, evidenceImage);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
