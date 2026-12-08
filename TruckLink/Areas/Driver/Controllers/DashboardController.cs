using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Driver.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.Controllers;

[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var activeStatuses = new[]
        {
            ShipmentStatus.Assigned,
            ShipmentStatus.GoingToPickup,
            ShipmentStatus.PickedUp,
            ShipmentStatus.InTransit,
            ShipmentStatus.Delivered
        };

        var activeTripsCount = await _dbContext.Shipments
            .AsNoTracking()
            .CountAsync(s => s.AssignedDriverId == driver.Id && activeStatuses.Contains(s.Status));

        var totalVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .CountAsync(v => v.DriverId == driver.Id && !v.IsDeleted);

        var verifiedVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .CountAsync(v => v.DriverId == driver.Id && !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Verified);

        var recentOpenShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredBodyType)
            .Where(s => s.Status == ShipmentStatus.Open)
            .OrderByDescending(s => s.CreatedAt)
            .Take(5)
            .ToListAsync();

        var recentNotifications = await _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .ToListAsync();

        var vm = new DriverDashboardViewModel
        {
            FullName = driver.User.FullName,
            AvatarUrl = driver.User.AvatarUrl,
            VerificationStatus = driver.VerificationStatus,
            RejectionReason = driver.RejectionReason,
            ActiveTripsCount = activeTripsCount,
            CompletedTripsCount = driver.CompletedTripsCount,
            TotalVehiclesCount = totalVehicles,
            VerifiedVehiclesCount = verifiedVehicles,
            AverageRating = driver.AverageRating,
            RecentOpenShipments = recentOpenShipments,
            RecentNotifications = recentNotifications
        };

        return View(vm);
    }
}
