using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Driver.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Driver.Controllers;

/// <summary>
/// Quản lý phương tiện công ty phía Tài xế (Model A):
/// Tài xế xem xe được phân công phụ trách và gửi đề xuất bảo trì/sửa chữa.
/// Việc thêm/sửa/xóa tài sản xe thuộc thẩm quyền Admin/Điều phối viên.
/// </summary>
[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class VehiclesController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public VehiclesController(
        ApplicationDbContext dbContext,
        INotificationService notificationService,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Include(v => v.LoadCapacity)
            .Include(v => v.Maintenances.Where(m => m.Status != MaintenanceStatus.Completed))
            .Where(v => v.DriverId == driver.Id && !v.IsDeleted)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

        ViewBag.DriverVerificationStatus = driver.VerificationStatus;
        return View(vehicles);
    }

    public async Task<IActionResult> Details(int id)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Include(v => v.LoadCapacity)
            .Include(v => v.Maintenances.OrderByDescending(m => m.CreatedAt).Take(10))
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        return View(vehicle);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportMaintenance(
        int vehicleId,
        string maintenanceType,
        string description,
        int? odometerKm)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles
            .FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(maintenanceType) || string.IsNullOrWhiteSpace(description))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập loại sự cố và mô tả tình trạng kỹ thuật của xe.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;

        if (odometerKm.HasValue && odometerKm.Value > vehicle.CurrentOdometerKm)
        {
            vehicle.CurrentOdometerKm = odometerKm.Value;
        }

        var ticket = new VehicleMaintenance
        {
            VehicleId = vehicle.Id,
            MaintenanceType = maintenanceType.Trim(),
            Description = description.Trim(),
            Cost = 0m,
            StartDate = now,
            OdometerKm = odometerKm ?? vehicle.CurrentOdometerKm,
            Status = MaintenanceStatus.Scheduled,
            ReportedByUserId = userId,
            CreatedAt = now
        };

        _dbContext.VehicleMaintenances.Add(ticket);
        await _dbContext.SaveChangesAsync();

        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        var dispatchers = await _userManager.GetUsersInRoleAsync(AppRoles.Dispatcher);
        var staffIds = admins.Concat(dispatchers).Where(u => u.IsActive).Select(u => u.Id).Distinct().ToList();

        if (staffIds.Count > 0)
        {
            await _notificationService.CreateBatchAsync(
                staffIds,
                $"Đề xuất bảo dưỡng xe {vehicle.LicensePlate}",
                $"Tài xế báo cáo: {ticket.MaintenanceType} - {ticket.Description}",
                NotificationType.System,
                nameof(VehicleMaintenance),
                ticket.Id,
                "/Admin/Maintenance");
        }

        TempData["SuccessMessage"] = $"Đã gửi yêu cầu bảo dưỡng/sửa chữa cho xe {vehicle.LicensePlate} tới bộ phận Kỹ thuật & Điều phối.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Create() => Forbid();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(VehicleFormViewModel model) => Forbid();

    [HttpGet]
    public IActionResult Edit(int id) => Forbid();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, VehicleFormViewModel model) => Forbid();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id) => Forbid();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleAvailability(int id) => Forbid();

    private async Task<Models.Entities.Driver?> GetCurrentDriverAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _dbContext.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
    }
}
