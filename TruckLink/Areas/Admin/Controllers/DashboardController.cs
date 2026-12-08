using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Helpers;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var totalDrivers = await _dbContext.Drivers.AsNoTracking().CountAsync();
        var totalShippers = await _dbContext.Shippers.AsNoTracking().CountAsync();
        var totalVehicles = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted);

        var statusCounts = await _dbContext.Shipments
            .AsNoTracking()
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountFor(params ShipmentStatus[] statuses) =>
            statusCounts.Where(x => statuses.Contains(x.Status)).Sum(x => x.Count);

        var pendingDriversCount = await _dbContext.Drivers.AsNoTracking().CountAsync(d => d.VerificationStatus == AccountVerificationStatus.Pending);
        var pendingVehiclesCount = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending);
        var openComplaintsCount = await _dbContext.Complaints.AsNoTracking().CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating);

        // Biểu đồ 14 ngày gần nhất
        var startDate = DateTime.UtcNow.Date.AddDays(-13);
        var dailyRaw = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.CreatedAt >= startDate)
            .GroupBy(s => s.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync();

        var dailyLabels = new List<string>();
        var dailyCounts = new List<int>();
        for (var i = 0; i < 14; i++)
        {
            var d = startDate.AddDays(i);
            dailyLabels.Add(d.ToString("dd/MM"));
            dailyCounts.Add(dailyRaw.FirstOrDefault(x => x.Date == d)?.Count ?? 0);
        }

        var statusLabels = new List<string>();
        var statusSeries = new List<int>();
        foreach (ShipmentStatus st in Enum.GetValues(typeof(ShipmentStatus)))
        {
            var c = CountFor(st);
            if (c > 0)
            {
                statusLabels.Add(ShipmentStatusHelper.GetBadge(st).Label);
                statusSeries.Add(c);
            }
        }

        var pendingDrivers = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.VerificationStatus == AccountVerificationStatus.Pending)
            .OrderByDescending(d => d.CreatedAt)
            .Take(5)
            .ToListAsync();

        var pendingVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending)
            .OrderByDescending(v => v.CreatedAt)
            .Take(5)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            TotalDrivers = totalDrivers,
            TotalShippers = totalShippers,
            TotalVehicles = totalVehicles,
            TotalShipments = statusCounts.Sum(x => x.Count),
            OpenShipments = CountFor(ShipmentStatus.Open),
            InTransitShipments = CountFor(ShipmentStatus.Assigned, ShipmentStatus.GoingToPickup, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.Delivered),
            CompletedShipments = CountFor(ShipmentStatus.Completed),
            PendingVerifications = pendingDriversCount + pendingVehiclesCount,
            OpenComplaints = openComplaintsCount,
            DailyLabels = dailyLabels,
            DailyShipmentCounts = dailyCounts,
            StatusLabels = statusLabels,
            StatusCounts = statusSeries,
            PendingDrivers = pendingDrivers,
            PendingVehicles = pendingVehicles
        };

        return View(vm);
    }
}
