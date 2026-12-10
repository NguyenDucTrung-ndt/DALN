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
public class MaintenanceController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public MaintenanceController(ApplicationDbContext dbContext, IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(MaintenanceStatus? status = null, string? keyword = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var limit = today.AddDays(30);
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var expiringVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Where(v => !v.IsDeleted && v.InspectionExpiryDate.HasValue && v.InspectionExpiryDate.Value <= limit)
            .OrderBy(v => v.InspectionExpiryDate)
            .ToListAsync();

        var expiringDrivers = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.User.IsActive && d.LicenseExpiryDate.HasValue && d.LicenseExpiryDate.Value <= limit)
            .OrderBy(d => d.LicenseExpiryDate)
            .ToListAsync();

        var ticketsQuery = _dbContext.VehicleMaintenances
            .AsNoTracking()
            .Include(m => m.Vehicle).ThenInclude(v => v.VehicleType)
            .Include(m => m.ReportedByUser)
            .AsQueryable();

        if (status.HasValue)
        {
            ticketsQuery = ticketsQuery.Where(m => m.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            ticketsQuery = ticketsQuery.Where(m =>
                m.Vehicle.LicensePlate.Contains(kw) ||
                m.MaintenanceType.Contains(kw) ||
                m.Description.Contains(kw));
        }

        var tickets = await ticketsQuery
            .OrderBy(m => m.Status == MaintenanceStatus.Completed)
            .ThenByDescending(m => m.StartDate)
            .Take(50)
            .ToListAsync();

        var maintVehiclesCount = await _dbContext.Vehicles
            .AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Maintenance);

        var monthlyCost = await _dbContext.VehicleMaintenances
            .AsNoTracking()
            .Where(m => m.StartDate >= monthStart)
            .SumAsync(m => (decimal?)m.Cost) ?? 0m;

        var allVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Where(v => !v.IsDeleted)
            .OrderBy(v => v.LicensePlate)
            .ToListAsync();

        return View(new AdminMaintenanceViewModel
        {
            StatusFilter = status,
            Keyword = keyword,
            VehiclesInMaintenanceCount = maintVehiclesCount,
            ExpiringInspectionCount = expiringVehicles.Count,
            ExpiringLicenseCount = expiringDrivers.Count,
            MonthlyMaintenanceCost = monthlyCost,
            ExpiringVehicles = expiringVehicles,
            ExpiringDrivers = expiringDrivers,
            Tickets = tickets,
            VehiclesList = allVehicles.Select(v => new SelectListItem($"{v.LicensePlate} ({v.HomeDepot ?? "N/A"})", v.Id.ToString()))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int vehicleId,
        string maintenanceType,
        string description,
        decimal cost,
        DateTime startDate,
        DateOnly? nextServiceDate,
        int? odometerKm)
    {
        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted);
        if (vehicle == null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy phương tiện được chọn.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(maintenanceType) || string.IsNullOrWhiteSpace(description))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ loại bảo trì và mô tả công việc.";
            return RedirectToAction(nameof(Index));
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;

        var ticket = new VehicleMaintenance
        {
            VehicleId = vehicle.Id,
            MaintenanceType = maintenanceType.Trim(),
            Description = description.Trim(),
            Cost = Math.Max(0m, cost),
            StartDate = startDate == default ? now : startDate,
            NextServiceDate = nextServiceDate,
            OdometerKm = odometerKm ?? vehicle.CurrentOdometerKm,
            Status = MaintenanceStatus.InProgress,
            CreatedByUserId = adminUserId,
            CreatedAt = now
        };

        vehicle.OperationalStatus = VehicleOperationalStatus.Maintenance;
        vehicle.IsAvailable = false;
        if (odometerKm.HasValue && odometerKm.Value > vehicle.CurrentOdometerKm)
        {
            vehicle.CurrentOdometerKm = odometerKm.Value;
        }
        vehicle.UpdatedAt = now;

        _dbContext.VehicleMaintenances.Add(ticket);
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "StartVehicleMaintenance", nameof(VehicleMaintenance), ticket.Id.ToString(),
            null, vehicle.LicensePlate, $"Đưa xe {vehicle.LicensePlate} vào xưởng ({ticket.MaintenanceType})",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã tạo phiếu bảo trì cho xe {vehicle.LicensePlate}. Xe đã tạm khóa điều phối.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, decimal? finalCost, DateOnly? newInspectionExpiryDate)
    {
        var ticket = await _dbContext.VehicleMaintenances
            .Include(m => m.Vehicle)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (ticket == null)
        {
            return NotFound();
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;

        ticket.Status = MaintenanceStatus.Completed;
        ticket.CompletedDate = now;
        if (finalCost.HasValue && finalCost.Value >= 0)
        {
            ticket.Cost = finalCost.Value;
        }

        if (ticket.MaintenanceType.Contains("Đăng kiểm", StringComparison.OrdinalIgnoreCase) &&
            newInspectionExpiryDate.HasValue)
        {
            ticket.Vehicle.InspectionExpiryDate = newInspectionExpiryDate.Value;
        }

        var hasOtherOpenInProgress = await _dbContext.VehicleMaintenances
            .AnyAsync(m => m.Id != ticket.Id &&
                           m.VehicleId == ticket.VehicleId &&
                           m.Status == MaintenanceStatus.InProgress);

        if (!hasOtherOpenInProgress && ticket.Vehicle.OperationalStatus == VehicleOperationalStatus.Maintenance)
        {
            ticket.Vehicle.OperationalStatus = VehicleOperationalStatus.Ready;
            ticket.Vehicle.IsAvailable = true;
            ticket.Vehicle.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "CompleteVehicleMaintenance", nameof(VehicleMaintenance), ticket.Id.ToString(),
            MaintenanceStatus.InProgress.ToString(), MaintenanceStatus.Completed.ToString(),
            $"Hoàn tất bảo trì xe {ticket.Vehicle.LicensePlate}, chi phí {ticket.Cost:N0} VNĐ",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã hoàn tất phiếu bảo trì cho xe {ticket.Vehicle.LicensePlate}. Xe sẵn sàng điều phối trở lại.";
        return RedirectToAction(nameof(Index));
    }
}
