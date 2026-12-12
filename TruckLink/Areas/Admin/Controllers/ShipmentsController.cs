using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class ShipmentsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public ShipmentsController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index(string? keyword, ShipmentStatus? status, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var query = _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(s => s.ShipmentCode.Contains(kw) || s.CargoName.Contains(kw) || s.PickupProvince.Contains(kw) || s.DeliveryProvince.Contains(kw));
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Keyword = keyword;
        ViewBag.Status = status;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.VehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt)).ThenInclude(h => h.ChangedByUser)
            .Include(s => s.Complaints)
            .Include(s => s.Expenses)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        return View(shipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForceCancel(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập căn cứ/lý do hủy chuyến.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var shipment = await _dbContext.Shipments
            .Include(s => s.Shipper)
            .Include(s => s.AssignedDriver)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.Bookings)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.Status == ShipmentStatus.Completed || shipment.Status == ShipmentStatus.Cancelled)
        {
            TempData["ErrorMessage"] = "Chuyến hàng đã hoàn thành hoặc đã hủy trước đó.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var oldStatus = shipment.Status;
        var now = DateTime.UtcNow;
        var trimmedReason = reason.Trim();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        shipment.Status = ShipmentStatus.Cancelled;
        shipment.CancellationReason = trimmedReason;
        shipment.CancelledByUserId = adminUserId;
        shipment.CancelledAt = now;
        shipment.UpdatedAt = now;

        foreach (var activeBooking in shipment.Bookings.Where(b => b.Status == BookingStatus.Active))
        {
            activeBooking.Status = BookingStatus.Cancelled;
            activeBooking.CancelledAt = now;
            activeBooking.CancellationReason = $"Admin hủy chuyến: {trimmedReason}";
        }

        if (shipment.AssignedVehicle != null && shipment.AssignedVehicle.OperationalStatus == VehicleOperationalStatus.OnTrip)
        {
            shipment.AssignedVehicle.OperationalStatus = VehicleOperationalStatus.Ready;
            shipment.AssignedVehicle.UpdatedAt = now;
        }

        if (shipment.AssignedDriver != null && shipment.AssignedDriver.AvailabilityStatus == DriverAvailabilityStatus.OnTrip)
        {
            shipment.AssignedDriver.AvailabilityStatus = DriverAvailabilityStatus.Available;
            shipment.AssignedDriver.UpdatedAt = now;
        }

        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = adminUserId,
            OldStatus = oldStatus,
            NewStatus = ShipmentStatus.Cancelled,
            Note = $"Admin hủy chuyến: {trimmedReason}",
            ChangedAt = now
        });

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(
            adminUserId, "ForceCancelShipment", "Shipment", id.ToString(),
            oldStatus.ToString(), ShipmentStatus.Cancelled.ToString(),
            trimmedReason, HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            shipment.Shipper.UserId,
            $"Chuyến {shipment.ShipmentCode} đã bị Quản trị viên hủy",
            $"Lý do: {trimmedReason}", NotificationType.System, nameof(Shipment), shipment.Id,
            $"/Shipper/Shipments/Details/{shipment.Id}");

        if (shipment.AssignedDriver != null)
        {
            await _notificationService.CreateAndSendAsync(
                shipment.AssignedDriver.UserId,
                $"Chuyến {shipment.ShipmentCode} đã bị Quản trị viên hủy",
                $"Lý do: {trimmedReason}", NotificationType.System, nameof(Shipment), shipment.Id,
                $"/Driver/Trips/Details/{shipment.Id}");
        }

        TempData["SuccessMessage"] = $"Đã hủy chuyến {shipment.ShipmentCode}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Waybill(int id)
    {
        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.VehicleType)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.BodyType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        ViewBag.BackUrl = Url.Action(nameof(Details), new { id });
        return View("~/Views/Shared/Waybill.cshtml", shipment);
    }
}
