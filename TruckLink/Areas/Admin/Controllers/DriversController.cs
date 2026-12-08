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
public class DriversController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public DriversController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index(string? keyword, AccountVerificationStatus? status, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var query = _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(d =>
                d.User.FullName.Contains(kw) ||
                (d.User.Email != null && d.User.Email.Contains(kw)) ||
                (d.User.PhoneNumber != null && d.User.PhoneNumber.Contains(kw)));
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.VerificationStatus == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(d => d.VerificationStatus == AccountVerificationStatus.Pending)
            .ThenByDescending(d => d.CreatedAt)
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
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Documents.OrderByDescending(doc => doc.UploadedAt))
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted)).ThenInclude(v => v.VehicleType)
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted)).ThenInclude(v => v.BodyType)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (driver == null)
        {
            return NotFound();
        }

        return View(driver);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var driver = await _dbContext.Drivers
            .Include(d => d.User)
            .Include(d => d.Documents)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (driver == null)
        {
            return NotFound();
        }

        var oldStatus = driver.VerificationStatus.ToString();
        var now = DateTime.UtcNow;

        driver.VerificationStatus = AccountVerificationStatus.Verified;
        driver.RejectionReason = null;
        driver.VerifiedAt = now;
        driver.VerifiedByUserId = adminUserId;
        driver.UpdatedAt = now;

        foreach (var doc in driver.Documents.Where(doc => doc.VehicleId == null && doc.Status == DocumentStatus.Pending))
        {
            doc.Status = DocumentStatus.Approved;
            doc.ReviewedAt = now;
            doc.ReviewedByUserId = adminUserId;
        }

        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "ApproveDriver", "Driver", id.ToString(),
            oldStatus, AccountVerificationStatus.Verified.ToString(),
            "Duyệt hồ sơ tài xế", HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            driver.UserId,
            "Hồ sơ tài xế đã được xác minh",
            "Tài khoản tài xế của bạn đã được Quản trị viên duyệt. Bạn có thể nhận chuyến khi có phương tiện được duyệt.",
            NotificationType.VerificationResult, "Driver", driver.Id, "/Driver/Dashboard");

        TempData["SuccessMessage"] = $"Đã xác minh tài xế {driver.User.FullName}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do từ chối.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var driver = await _dbContext.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
        if (driver == null)
        {
            return NotFound();
        }

        var oldStatus = driver.VerificationStatus.ToString();
        driver.VerificationStatus = AccountVerificationStatus.Rejected;
        driver.RejectionReason = reason.Trim();
        driver.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "RejectDriver", "Driver", id.ToString(),
            oldStatus, AccountVerificationStatus.Rejected.ToString(),
            reason.Trim(), HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            driver.UserId,
            "Hồ sơ tài xế cần bổ sung",
            $"Hồ sơ của bạn bị từ chối với lý do: {reason.Trim()}",
            NotificationType.VerificationResult, "Driver", driver.Id, "/Driver/Profile");

        TempData["SuccessMessage"] = $"Đã từ chối hồ sơ tài xế {driver.User.FullName}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id, string? reason)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var driver = await _dbContext.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
        if (driver == null)
        {
            return NotFound();
        }

        var oldActive = driver.User.IsActive;
        driver.User.IsActive = !driver.User.IsActive;
        driver.User.UpdatedAt = DateTime.UtcNow;

        if (!driver.User.IsActive)
        {
            driver.VerificationStatus = AccountVerificationStatus.Suspended;
            driver.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Tài khoản bị khóa bởi Quản trị viên." : reason.Trim();
        }
        else if (driver.VerificationStatus == AccountVerificationStatus.Suspended)
        {
            driver.VerificationStatus = AccountVerificationStatus.Verified;
            driver.RejectionReason = null;
        }

        driver.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, driver.User.IsActive ? "UnlockDriver" : "LockDriver", "Driver", id.ToString(),
            $"IsActive={oldActive}", $"IsActive={driver.User.IsActive}",
            reason?.Trim(), HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = driver.User.IsActive
            ? $"Đã mở khóa tài khoản tài xế {driver.User.FullName}."
            : $"Đã khóa tài khoản tài xế {driver.User.FullName}.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
