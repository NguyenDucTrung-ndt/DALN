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
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class ShippersController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public ShippersController(ApplicationDbContext dbContext, IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<IActionResult> Index(string? keyword, AccountVerificationStatus? status, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var query = _dbContext.Shippers
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Shipments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(s =>
                s.User.FullName.Contains(kw) ||
                (s.CompanyName != null && s.CompanyName.Contains(kw)) ||
                (s.User.Email != null && s.User.Email.Contains(kw)));
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.VerificationStatus == status.Value);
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
        var shipper = await _dbContext.Shippers
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Shipments.OrderByDescending(sh => sh.CreatedAt).Take(20))
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipper == null)
        {
            return NotFound();
        }

        return View(shipper);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var shipper = await _dbContext.Shippers.FirstOrDefaultAsync(s => s.Id == id);
        if (shipper == null)
        {
            return NotFound();
        }

        var oldStatus = shipper.VerificationStatus.ToString();
        shipper.VerificationStatus = AccountVerificationStatus.Verified;
        shipper.RejectionReason = null;
        shipper.VerifiedAt = DateTime.UtcNow;
        shipper.VerifiedByUserId = adminUserId;
        shipper.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "ApproveShipper", "Shipper", id.ToString(),
            oldStatus, AccountVerificationStatus.Verified.ToString(),
            "Xác minh chủ hàng", HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = "Đã xác minh hồ sơ chủ hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id, string? reason)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var shipper = await _dbContext.Shippers.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (shipper == null)
        {
            return NotFound();
        }

        var oldActive = shipper.User.IsActive;
        shipper.User.IsActive = !shipper.User.IsActive;
        shipper.User.UpdatedAt = DateTime.UtcNow;

        if (!shipper.User.IsActive)
        {
            shipper.VerificationStatus = AccountVerificationStatus.Suspended;
            shipper.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Tài khoản bị khóa bởi Quản trị viên." : reason.Trim();
        }
        else if (shipper.VerificationStatus == AccountVerificationStatus.Suspended)
        {
            shipper.VerificationStatus = AccountVerificationStatus.Verified;
            shipper.RejectionReason = null;
        }

        shipper.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, shipper.User.IsActive ? "UnlockShipper" : "LockShipper", "Shipper", id.ToString(),
            $"IsActive={oldActive}", $"IsActive={shipper.User.IsActive}",
            reason?.Trim(), HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = shipper.User.IsActive ? "Đã mở khóa tài khoản chủ hàng." : "Đã khóa tài khoản chủ hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
