using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.Admin)]
public class VehiclesController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public VehiclesController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index(string? keyword, VehicleVerificationStatus? status, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var query = _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => !v.IsDeleted);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(v => v.LicensePlate.Contains(kw) || v.Driver.User.FullName.Contains(kw));
        }

        if (status.HasValue)
        {
            query = query.Where(v => v.VerificationStatus == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(v => v.VerificationStatus == VehicleVerificationStatus.Pending)
            .ThenByDescending(v => v.CreatedAt)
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
        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Include(v => v.LoadCapacity)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        return View(vehicle);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vehicle = await _dbContext.Vehicles
            .Include(v => v.Driver)
            .Include(v => v.Documents)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        var oldStatus = vehicle.VerificationStatus.ToString();
        var now = DateTime.UtcNow;

        vehicle.VerificationStatus = VehicleVerificationStatus.Verified;
        vehicle.RejectionReason = null;
        vehicle.VerifiedAt = now;
        vehicle.VerifiedByUserId = adminUserId;
        vehicle.UpdatedAt = now;

        foreach (var doc in vehicle.Documents.Where(d => d.Status == DocumentStatus.Pending))
        {
            doc.Status = DocumentStatus.Approved;
            doc.ReviewedAt = now;
            doc.ReviewedByUserId = adminUserId;
        }

        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "ApproveVehicle", "Vehicle", id.ToString(),
            oldStatus, VehicleVerificationStatus.Verified.ToString(),
            $"Duyệt phương tiện {vehicle.LicensePlate}", HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            vehicle.Driver.UserId,
            $"Phương tiện {vehicle.LicensePlate} đã được duyệt",
            "Phương tiện của bạn đã đạt kiểm duyệt và sẵn sàng chọn khi nhận chuyến.",
            NotificationType.VerificationResult, "Vehicle", vehicle.Id, $"/Driver/Vehicles/Details/{vehicle.Id}");

        TempData["SuccessMessage"] = $"Đã xác minh phương tiện {vehicle.LicensePlate}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do từ chối phương tiện.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vehicle = await _dbContext.Vehicles.Include(v => v.Driver).FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        var oldStatus = vehicle.VerificationStatus.ToString();
        vehicle.VerificationStatus = VehicleVerificationStatus.Rejected;
        vehicle.RejectionReason = reason.Trim();
        vehicle.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "RejectVehicle", "Vehicle", id.ToString(),
            oldStatus, VehicleVerificationStatus.Rejected.ToString(),
            reason.Trim(), HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            vehicle.Driver.UserId,
            $"Phương tiện {vehicle.LicensePlate} bị từ chối",
            $"Lý do: {reason.Trim()}. Vui lòng chỉnh sửa hoặc bổ sung giấy tờ.",
            NotificationType.VerificationResult, "Vehicle", vehicle.Id, $"/Driver/Vehicles/Edit/{vehicle.Id}");

        TempData["SuccessMessage"] = $"Đã từ chối phương tiện {vehicle.LicensePlate}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id, string? reason)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vehicle = await _dbContext.Vehicles.Include(v => v.Driver).FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        var oldStatus = vehicle.VerificationStatus.ToString();
        var isCurrentlyLocked = vehicle.VerificationStatus == VehicleVerificationStatus.Locked;
        vehicle.VerificationStatus = isCurrentlyLocked ? VehicleVerificationStatus.Verified : VehicleVerificationStatus.Locked;
        vehicle.RejectionReason = isCurrentlyLocked ? null : (string.IsNullOrWhiteSpace(reason) ? "Phương tiện bị khóa do vi phạm." : reason.Trim());
        vehicle.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, isCurrentlyLocked ? "UnlockVehicle" : "LockVehicle", "Vehicle", id.ToString(),
            oldStatus, vehicle.VerificationStatus.ToString(),
            reason?.Trim(), HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = isCurrentlyLocked
            ? $"Đã mở khóa phương tiện {vehicle.LicensePlate}."
            : $"Đã khóa phương tiện {vehicle.LicensePlate}.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
