using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class DriversController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public DriversController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index(
        string? keyword,
        AccountVerificationStatus? status,
        string? depot,
        DriverAvailabilityStatus? availability,
        string? licenseClass,
        bool expiringSoon = false,
        int page = 1)
    {
        const int pageSize = 20;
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
                (d.EmployeeCode != null && d.EmployeeCode.Contains(kw)) ||
                (d.LicenseNumber != null && d.LicenseNumber.Contains(kw)) ||
                (d.User.Email != null && d.User.Email.Contains(kw)) ||
                (d.User.PhoneNumber != null && d.User.PhoneNumber.Contains(kw)));
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.VerificationStatus == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(depot))
        {
            query = query.Where(d => d.BaseDepot == depot);
        }

        if (availability.HasValue)
        {
            query = query.Where(d => d.AvailabilityStatus == availability.Value);
        }

        if (!string.IsNullOrWhiteSpace(licenseClass))
        {
            query = query.Where(d => d.LicenseClass == licenseClass);
        }

        if (expiringSoon)
        {
            var limit = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
            query = query.Where(d => d.LicenseExpiryDate.HasValue && d.LicenseExpiryDate.Value <= limit);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(d => d.VerificationStatus == AccountVerificationStatus.Pending)
            .ThenBy(d => d.EmployeeCode ?? "ZZZ")
            .ThenByDescending(d => d.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Keyword = keyword;
        ViewBag.Status = status;
        ViewBag.Depot = depot;
        ViewBag.Availability = availability;
        ViewBag.LicenseClass = licenseClass;
        ViewBag.ExpiringSoon = expiringSoon;
        ViewBag.TotalDrivers = await _dbContext.Drivers.AsNoTracking().CountAsync();
        ViewBag.FilteredCount = totalCount;
        ViewBag.Depots = FleetDemoSeeder.CompanyDepots;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
        return View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var vm = new AdminCreateDriverViewModel
        {
            Depots = FleetDemoSeeder.CompanyDepots.Select(d => new SelectListItem(d, d))
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateDriverViewModel model)
    {
        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), $"Email '{email}' đã tồn tại trong hệ thống.");
        }

        var employeeCode = model.EmployeeCode?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(employeeCode) &&
            await _dbContext.Drivers.AnyAsync(d => d.EmployeeCode == employeeCode))
        {
            ModelState.AddModelError(nameof(model.EmployeeCode), $"Mã nhân viên '{employeeCode}' đã được sử dụng.");
        }

        if (!ModelState.IsValid)
        {
            model.Depots = FleetDemoSeeder.CompanyDepots.Select(d => new SelectListItem(d, d));
            return View(model);
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(employeeCode))
        {
            var nextNum = await _dbContext.Drivers.CountAsync() + 1;
            employeeCode = $"TX-{nextNum:D3}";
            while (await _dbContext.Drivers.AnyAsync(d => d.EmployeeCode == employeeCode))
            {
                nextNum++;
                employeeCode = $"TX-{nextNum:D3}";
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            Address = $"Bãi xe {model.BaseDepot}",
            IsActive = true,
            CreatedAt = now
        };

        var userRes = await _userManager.CreateAsync(user, model.Password);
        if (!userRes.Succeeded)
        {
            foreach (var err in userRes.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            await transaction.RollbackAsync();
            model.Depots = FleetDemoSeeder.CompanyDepots.Select(d => new SelectListItem(d, d));
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Driver);

        var driver = new Models.Entities.Driver
        {
            UserId = user.Id,
            EmployeeCode = employeeCode,
            IdentityNumber = model.IdentityNumber?.Trim(),
            LicenseNumber = model.LicenseNumber.Trim().ToUpperInvariant(),
            LicenseClass = model.LicenseClass.Trim().ToUpperInvariant(),
            LicenseExpiryDate = model.LicenseExpiryDate,
            YearsOfExperience = model.YearsOfExperience,
            BaseDepot = model.BaseDepot,
            HireDate = DateOnly.FromDateTime(DateTime.Today),
            BaseSalary = model.BaseSalary,
            TripAllowanceRate = model.TripAllowanceRate,
            AvailabilityStatus = DriverAvailabilityStatus.Available,
            VerificationStatus = AccountVerificationStatus.Verified,
            VerifiedAt = now,
            VerifiedByUserId = adminUserId,
            CreatedAt = now
        };

        _dbContext.Drivers.Add(driver);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(
            adminUserId, "CreateCompanyDriver", nameof(Models.Entities.Driver), driver.Id.ToString(),
            null, driver.EmployeeCode, $"Tạo tài xế nhân viên {user.FullName} ({email})",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã thêm tài xế nhân viên {driver.EmployeeCode} – {user.FullName} thành công.";
        return RedirectToAction(nameof(Details), new { id = driver.Id });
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
    public async Task<IActionResult> UpdateAvailability(int id, DriverAvailabilityStatus availability)
    {
        var driver = await _dbContext.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
        if (driver == null)
        {
            return NotFound();
        }

        var old = driver.AvailabilityStatus.ToString();
        driver.AvailabilityStatus = availability;
        driver.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _auditLogService.LogAsync(
            adminUserId, "UpdateDriverAvailability", nameof(Models.Entities.Driver), id.ToString(),
            old, availability.ToString(), $"Cập nhật trạng thái trực tài xế {driver.User.FullName}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái làm việc của tài xế {driver.User.FullName}.";
        return RedirectToAction(nameof(Details), new { id });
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
            "Tài khoản tài xế của bạn đã được kích hoạt để nhận lệnh điều xe từ công ty.",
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
