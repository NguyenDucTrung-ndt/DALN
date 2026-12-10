using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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

    public async Task<IActionResult> Index(
        string? keyword,
        VehicleVerificationStatus? status,
        VehicleOperationalStatus? operationalStatus,
        string? depot,
        int? vehicleTypeId,
        bool expiringSoon = false,
        int page = 1)
    {
        const int pageSize = 20;
        page = Math.Max(1, page);

        var query = _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver!).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => !v.IsDeleted);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(v =>
                v.LicensePlate.Contains(kw) ||
                (v.Brand != null && v.Brand.Contains(kw)) ||
                (v.Driver != null && v.Driver.User.FullName.Contains(kw)));
        }

        if (status.HasValue)
        {
            query = query.Where(v => v.VerificationStatus == status.Value);
        }

        if (operationalStatus.HasValue)
        {
            query = query.Where(v => v.OperationalStatus == operationalStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(depot))
        {
            query = query.Where(v => v.HomeDepot == depot);
        }

        if (vehicleTypeId.HasValue)
        {
            query = query.Where(v => v.VehicleTypeId == vehicleTypeId.Value);
        }

        if (expiringSoon)
        {
            var limit = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
            query = query.Where(v => v.InspectionExpiryDate.HasValue && v.InspectionExpiryDate.Value <= limit);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(v => v.VerificationStatus == VehicleVerificationStatus.Pending)
            .ThenBy(v => v.OperationalStatus)
            .ThenBy(v => v.LicensePlate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Keyword = keyword;
        ViewBag.Status = status;
        ViewBag.OperationalStatus = operationalStatus;
        ViewBag.Depot = depot;
        ViewBag.VehicleTypeId = vehicleTypeId;
        ViewBag.ExpiringSoon = expiringSoon;
        ViewBag.TotalFleetCount = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted);
        ViewBag.ReadyCount = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Ready);
        ViewBag.OnTripCount = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.OnTrip);
        ViewBag.MaintCount = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Maintenance);
        ViewBag.FilteredCount = totalCount;
        ViewBag.Depots = FleetDemoSeeder.CompanyDepots;
        ViewBag.VehicleTypes = await _dbContext.VehicleTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.DisplayOrder).ToListAsync();
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new AdminVehicleFormViewModel();
        await PopulateSelectListsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminVehicleFormViewModel model)
    {
        var plate = NormalizePlate(model.LicensePlate);
        if (await _dbContext.Vehicles.AnyAsync(v => !v.IsDeleted && v.LicensePlate == plate))
        {
            ModelState.AddModelError(nameof(model.LicensePlate), $"Biển số xe '{plate}' đã tồn tại trong đội xe.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync(model);
            return View(model);
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;

        var vehicle = new Vehicle
        {
            DriverId = model.DriverId,
            LicensePlate = plate,
            VehicleTypeId = model.VehicleTypeId,
            BodyTypeId = model.BodyTypeId,
            LoadCapacityId = model.LoadCapacityId,
            PayloadCapacityTons = model.PayloadCapacityTons,
            ContainerSizeFeet = model.ContainerSizeFeet,
            LengthMeters = model.LengthMeters,
            WidthMeters = model.WidthMeters,
            HeightMeters = model.HeightMeters,
            CargoVolumeM3 = (model.LengthMeters.HasValue && model.WidthMeters.HasValue && model.HeightMeters.HasValue)
                ? Math.Round(model.LengthMeters.Value * model.WidthMeters.Value * model.HeightMeters.Value, 2)
                : null,
            Brand = model.Brand?.Trim(),
            ManufactureYear = model.ManufactureYear,
            HomeDepot = model.HomeDepot,
            CurrentOdometerKm = model.CurrentOdometerKm,
            InspectionExpiryDate = model.InspectionExpiryDate,
            VerificationStatus = VehicleVerificationStatus.Verified,
            OperationalStatus = model.OperationalStatus,
            IsAvailable = model.OperationalStatus is VehicleOperationalStatus.Ready or VehicleOperationalStatus.OnTrip,
            VerifiedAt = now,
            VerifiedByUserId = adminUserId,
            CreatedAt = now
        };

        _dbContext.Vehicles.Add(vehicle);
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "CreateCompanyVehicle", nameof(Vehicle), vehicle.Id.ToString(),
            null, plate, $"Thêm xe công ty {plate} ({model.HomeDepot})",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã thêm xe công ty {plate} vào đội xe thành công.";
        return RedirectToAction(nameof(Details), new { id = vehicle.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _dbContext.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        var vm = new AdminVehicleFormViewModel
        {
            Id = vehicle.Id,
            LicensePlate = vehicle.LicensePlate,
            VehicleTypeId = vehicle.VehicleTypeId,
            BodyTypeId = vehicle.BodyTypeId,
            LoadCapacityId = vehicle.LoadCapacityId,
            PayloadCapacityTons = vehicle.PayloadCapacityTons,
            ContainerSizeFeet = vehicle.ContainerSizeFeet,
            LengthMeters = vehicle.LengthMeters,
            WidthMeters = vehicle.WidthMeters,
            HeightMeters = vehicle.HeightMeters,
            Brand = vehicle.Brand,
            ManufactureYear = vehicle.ManufactureYear,
            HomeDepot = vehicle.HomeDepot ?? FleetDemoSeeder.CompanyDepots[0],
            CurrentOdometerKm = vehicle.CurrentOdometerKm,
            InspectionExpiryDate = vehicle.InspectionExpiryDate,
            DriverId = vehicle.DriverId,
            OperationalStatus = vehicle.OperationalStatus
        };

        await PopulateSelectListsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminVehicleFormViewModel model)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        var plate = NormalizePlate(model.LicensePlate);
        if (await _dbContext.Vehicles.AnyAsync(v => !v.IsDeleted && v.Id != id && v.LicensePlate == plate))
        {
            ModelState.AddModelError(nameof(model.LicensePlate), $"Biển số xe '{plate}' đã tồn tại cho phương tiện khác.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            await PopulateSelectListsAsync(model);
            return View(model);
        }

        vehicle.LicensePlate = plate;
        vehicle.VehicleTypeId = model.VehicleTypeId;
        vehicle.BodyTypeId = model.BodyTypeId;
        vehicle.LoadCapacityId = model.LoadCapacityId;
        vehicle.PayloadCapacityTons = model.PayloadCapacityTons;
        vehicle.ContainerSizeFeet = model.ContainerSizeFeet;
        vehicle.LengthMeters = model.LengthMeters;
        vehicle.WidthMeters = model.WidthMeters;
        vehicle.HeightMeters = model.HeightMeters;
        vehicle.CargoVolumeM3 = (model.LengthMeters.HasValue && model.WidthMeters.HasValue && model.HeightMeters.HasValue)
            ? Math.Round(model.LengthMeters.Value * model.WidthMeters.Value * model.HeightMeters.Value, 2)
            : vehicle.CargoVolumeM3;
        vehicle.Brand = model.Brand?.Trim();
        vehicle.ManufactureYear = model.ManufactureYear;
        vehicle.HomeDepot = model.HomeDepot;
        vehicle.CurrentOdometerKm = model.CurrentOdometerKm;
        vehicle.InspectionExpiryDate = model.InspectionExpiryDate;
        vehicle.DriverId = model.DriverId;
        vehicle.OperationalStatus = model.OperationalStatus;
        vehicle.IsAvailable = model.OperationalStatus is VehicleOperationalStatus.Ready or VehicleOperationalStatus.OnTrip;
        vehicle.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _auditLogService.LogAsync(
            adminUserId, "EditCompanyVehicle", nameof(Vehicle), vehicle.Id.ToString(),
            null, plate, $"Cập nhật thông tin xe {plate}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã cập nhật phương tiện {plate}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver!).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Include(v => v.LoadCapacity)
            .Include(v => v.Maintenances.OrderByDescending(m => m.StartDate).Take(10))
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

        if (vehicle.Driver != null)
        {
            await _notificationService.CreateAndSendAsync(
                vehicle.Driver.UserId,
                $"Phương tiện {vehicle.LicensePlate} đã được duyệt",
                "Phương tiện đã đạt kiểm duyệt và sẵn sàng điều phối.",
                NotificationType.VerificationResult, "Vehicle", vehicle.Id, $"/Driver/Vehicles/Details/{vehicle.Id}");
        }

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

        if (vehicle.Driver != null)
        {
            await _notificationService.CreateAndSendAsync(
                vehicle.Driver.UserId,
                $"Phương tiện {vehicle.LicensePlate} bị từ chối",
                $"Lý do: {reason.Trim()}. Vui lòng liên hệ Điều phối viên hoặc Quản trị viên.",
                NotificationType.VerificationResult, "Vehicle", vehicle.Id, $"/Driver/Vehicles/Details/{vehicle.Id}");
        }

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
        vehicle.OperationalStatus = isCurrentlyLocked ? VehicleOperationalStatus.Ready : VehicleOperationalStatus.Inactive;
        vehicle.IsAvailable = isCurrentlyLocked;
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

    private async Task PopulateSelectListsAsync(AdminVehicleFormViewModel model)
    {
        model.VehicleTypes = await _dbContext.VehicleTypes
            .AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.DisplayOrder)
            .Select(t => new SelectListItem(t.Name, t.Id.ToString()))
            .ToListAsync();

        model.BodyTypes = await _dbContext.VehicleBodyTypes
            .AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.DisplayOrder)
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToListAsync();

        model.LoadCapacities = await _dbContext.LoadCapacities
            .AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.DisplayOrder)
            .Select(c => new SelectListItem(c.Label, c.Id.ToString()))
            .ToListAsync();

        var drivers = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.User.IsActive && d.VerificationStatus == AccountVerificationStatus.Verified)
            .OrderBy(d => d.EmployeeCode ?? d.User.FullName)
            .ToListAsync();

        model.Drivers = drivers.Select(d =>
            new SelectListItem($"{d.EmployeeCode ?? "NV"} - {d.User.FullName} (Hạng {d.LicenseClass ?? "?"} • {d.BaseDepot ?? "N/A"})", d.Id.ToString()));

        model.Depots = FleetDemoSeeder.CompanyDepots.Select(d => new SelectListItem(d, d));
    }

    private static string NormalizePlate(string plate) =>
        string.IsNullOrWhiteSpace(plate) ? string.Empty : plate.Trim().ToUpperInvariant().Replace(" ", "");
}
