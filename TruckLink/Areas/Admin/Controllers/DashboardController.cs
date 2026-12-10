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
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index([FromQuery] int days = 14)
    {
        var rangeDays = days is 7 or 14 or 30 ? days : 14;

        var totalDrivers = await _dbContext.Drivers.AsNoTracking().CountAsync();
        var activeDrivers = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.VerificationStatus == AccountVerificationStatus.Verified && d.User.IsActive);
        var totalShippers = await _dbContext.Shippers.AsNoTracking().CountAsync();
        var totalVehicles = await _dbContext.Vehicles.AsNoTracking().CountAsync(v => !v.IsDeleted);
        var verifiedVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Verified);
        var readyVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Ready);
        var onTripVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.OnTrip);
        var maintVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.OperationalStatus == VehicleOperationalStatus.Maintenance);

        var todayLimit = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var expiringVehiclesCount = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.InspectionExpiryDate.HasValue && v.InspectionExpiryDate.Value <= todayLimit);
        var expiringDriversCount = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.User.IsActive && d.LicenseExpiryDate.HasValue && d.LicenseExpiryDate.Value <= todayLimit);

        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthlyRevenue = await _dbContext.Shipments.AsNoTracking()
            .Where(s => s.Status != ShipmentStatus.Cancelled && s.CreatedAt >= monthStart)
            .SumAsync(s => (decimal?)(s.FinalPrice ?? s.OfferedPrice)) ?? 0m;
        var monthlyExpenses = await _dbContext.TripExpenses.AsNoTracking()
            .Where(e => e.ExpenseDate >= monthStart)
            .SumAsync(e => (decimal?)e.Amount) ?? 0m;
        var monthlyMaint = await _dbContext.VehicleMaintenances.AsNoTracking()
            .Where(m => m.StartDate >= monthStart)
            .SumAsync(m => (decimal?)m.Cost) ?? 0m;
        var unpaidInvoices = await _dbContext.Invoices.AsNoTracking()
            .CountAsync(i => i.Status != PaymentStatus.Paid);

        var statusCounts = await _dbContext.Shipments
            .AsNoTracking()
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountFor(params ShipmentStatus[] statuses) =>
            statusCounts.Where(x => statuses.Contains(x.Status)).Sum(x => x.Count);

        var totalShipments = statusCounts.Sum(x => x.Count);
        var openShipments = CountFor(ShipmentStatus.Open);
        var inTransitShipments = CountFor(
            ShipmentStatus.Assigned,
            ShipmentStatus.GoingToPickup,
            ShipmentStatus.PickedUp,
            ShipmentStatus.InTransit,
            ShipmentStatus.Delivered);
        var completedShipments = CountFor(ShipmentStatus.Completed);
        var disputedOrCancelled = CountFor(ShipmentStatus.Disputed, ShipmentStatus.Cancelled);

        var pendingDriversCount = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.VerificationStatus == AccountVerificationStatus.Pending);
        var pendingVehiclesCount = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending);
        var openComplaintsCount = await _dbContext.Complaints.AsNoTracking()
            .CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating);

        var todayStart = DateTime.UtcNow.Date;
        var todayShipments = await _dbContext.Shipments.AsNoTracking()
            .CountAsync(s => s.CreatedAt >= todayStart);

        // Thời gian giao hàng trung bình từ dữ liệu thực tế hoặc OSRM ước tính
        var completedTimingPairs = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.Status == ShipmentStatus.Completed && s.AssignedAt.HasValue && s.CompletedAt.HasValue)
            .Select(s => new { s.AssignedAt, s.CompletedAt })
            .ToListAsync();

        int? avgDeliveryMinutes = null;
        if (completedTimingPairs.Count > 0)
        {
            var avgMins = completedTimingPairs
                .Select(x => Math.Max(1.0, (x.CompletedAt!.Value - x.AssignedAt!.Value).TotalMinutes))
                .Average();
            avgDeliveryMinutes = (int)Math.Round(avgMins, MidpointRounding.AwayFromZero);
        }
        else
        {
            var estimatedDurations = await _dbContext.Shipments
                .AsNoTracking()
                .Where(s => s.EstimatedDurationMinutes.HasValue && s.EstimatedDurationMinutes > 0)
                .Select(s => s.EstimatedDurationMinutes!.Value)
                .ToListAsync();
            if (estimatedDurations.Count > 0)
            {
                avgDeliveryMinutes = (int)Math.Round(estimatedDurations.Average(), MidpointRounding.AwayFromZero);
            }
        }

        var distanceValues = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.EstimatedDistanceKm.HasValue && s.EstimatedDistanceKm > 0)
            .Select(s => s.EstimatedDistanceKm!.Value)
            .ToListAsync();
        var avgDistanceKm = distanceValues.Count > 0
            ? Math.Round(distanceValues.Average(), 1, MidpointRounding.AwayFromZero)
            : 0m;

        var volumeAndWeight = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.Status != ShipmentStatus.Cancelled)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Weight = g.Sum(x => x.WeightTons),
                Volume = g.Sum(x => x.VolumeM3 ?? 0m)
            })
            .FirstOrDefaultAsync();

        var completionRate = totalShipments > 0
            ? Math.Round(completedShipments * 100.0 / totalShipments, 1, MidpointRounding.AwayFromZero)
            : 0.0;

        // Biểu đồ đường hiệu suất theo ngày (rangeDays ngày gần nhất)
        var startDate = DateTime.UtcNow.Date.AddDays(-(rangeDays - 1));
        var dailyRaw = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.CreatedAt >= startDate)
            .GroupBy(s => new { Date = s.CreatedAt.Date, s.Status })
            .Select(g => new { g.Key.Date, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        var dailyLabels = new List<string>(rangeDays);
        var dailyCounts = new List<int>(rangeDays);
        var dailyCompletedCounts = new List<int>(rangeDays);
        var dailyOpenOrIssueCounts = new List<int>(rangeDays);

        for (var i = 0; i < rangeDays; i++)
        {
            var d = startDate.AddDays(i);
            var dayItems = dailyRaw.Where(x => x.Date == d).ToList();
            dailyLabels.Add(d.ToString("dd/MM"));
            dailyCounts.Add(dayItems.Sum(x => x.Count));
            dailyCompletedCounts.Add(dayItems
                .Where(x => x.Status is ShipmentStatus.Completed or ShipmentStatus.Delivered or ShipmentStatus.InTransit or ShipmentStatus.PickedUp or ShipmentStatus.GoingToPickup or ShipmentStatus.Assigned)
                .Sum(x => x.Count));
            dailyOpenOrIssueCounts.Add(dayItems
                .Where(x => x.Status is ShipmentStatus.Open or ShipmentStatus.Disputed or ShipmentStatus.Cancelled)
                .Sum(x => x.Count));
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

        // Chuyến hàng đang hoạt động / gần đây cho widget tiến độ lộ trình
        var activeShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.AssignedVehicle)
            .Include(s => s.AssignedDriver).ThenInclude(d => d!.User)
            .Where(s => s.Status != ShipmentStatus.Cancelled)
            .OrderBy(s =>
                s.Status == ShipmentStatus.InTransit || s.Status == ShipmentStatus.PickedUp || s.Status == ShipmentStatus.GoingToPickup || s.Status == ShipmentStatus.Assigned
                    ? 0
                    : s.Status == ShipmentStatus.Delivered || s.Status == ShipmentStatus.Open ? 1 : 2)
            .ThenByDescending(s => s.UpdatedAt ?? s.CreatedAt)
            .Take(4)
            .ToListAsync();

        // Điểm ghim bản đồ giám sát từ các chuyến có tọa độ
        var geoShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.AssignedVehicle)
            .Include(s => s.AssignedDriver).ThenInclude(d => d!.User)
            .Where(s => s.PickupLatitude.HasValue && s.PickupLongitude.HasValue)
            .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
            .Take(25)
            .ToListAsync();

        var mapMarkers = geoShipments.Select(s =>
        {
            var statusGroup = s.Status switch
            {
                ShipmentStatus.InTransit or ShipmentStatus.PickedUp or ShipmentStatus.Delivered => "in_transit",
                ShipmentStatus.Assigned or ShipmentStatus.GoingToPickup => "pickup",
                ShipmentStatus.Completed => "completed",
                ShipmentStatus.Disputed or ShipmentStatus.Cancelled => "disputed",
                _ => "open"
            };

            return new AdminMapMarkerItem
            {
                ShipmentId = s.Id,
                ShipmentCode = s.ShipmentCode,
                LicensePlate = s.AssignedVehicle?.LicensePlate,
                DriverName = s.AssignedDriver?.User.FullName,
                PickupProvince = s.PickupProvince,
                DeliveryProvince = s.DeliveryProvince,
                Lat = s.PickupLatitude!.Value,
                Lng = s.PickupLongitude!.Value,
                DeliveryLat = s.DeliveryLatitude,
                DeliveryLng = s.DeliveryLongitude,
                StatusGroup = statusGroup,
                StatusLabel = ShipmentStatusHelper.GetBadge(s.Status).Label,
                DistanceKm = s.EstimatedDistanceKm
            };
        }).ToList();

        var pendingDrivers = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.VerificationStatus == AccountVerificationStatus.Pending)
            .OrderByDescending(d => d.CreatedAt)
            .Take(5)
            .ToListAsync();

        var pendingVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver!).ThenInclude(d => d.User)
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending)
            .OrderByDescending(v => v.CreatedAt)
            .Take(5)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            SelectedDays = rangeDays,
            TotalDrivers = totalDrivers,
            ActiveDrivers = activeDrivers,
            TotalShippers = totalShippers,
            TotalVehicles = totalVehicles,
            VerifiedVehicles = verifiedVehicles,
            ReadyVehiclesCount = readyVehicles,
            OnTripVehiclesCount = onTripVehicles,
            MaintenanceVehiclesCount = maintVehicles,
            ExpiringDocsCount = expiringVehiclesCount + expiringDriversCount,
            MonthlyRevenue = monthlyRevenue,
            MonthlyProfit = monthlyRevenue - monthlyExpenses - monthlyMaint,
            UnpaidInvoicesCount = unpaidInvoices,
            TotalShipments = totalShipments,
            TodayShipments = todayShipments,
            OpenShipments = openShipments,
            InTransitShipments = inTransitShipments,
            CompletedShipments = completedShipments,
            DisputedOrCancelledShipments = disputedOrCancelled,
            PendingVerifications = pendingDriversCount + pendingVehiclesCount,
            PendingDriversCount = pendingDriversCount,
            PendingVehiclesCount = pendingVehiclesCount,
            OpenComplaints = openComplaintsCount,
            CompletionRatePercent = completionRate,
            AverageDeliveryMinutes = avgDeliveryMinutes,
            AverageDistanceKm = avgDistanceKm,
            TotalWeightTons = volumeAndWeight?.Weight ?? 0m,
            TotalVolumeM3 = volumeAndWeight?.Volume ?? 0m,
            DailyLabels = dailyLabels,
            DailyShipmentCounts = dailyCounts,
            DailyCompletedCounts = dailyCompletedCounts,
            DailyOpenOrIssueCounts = dailyOpenOrIssueCounts,
            StatusLabels = statusLabels,
            StatusCounts = statusSeries,
            ActiveShipments = activeShipments,
            MapMarkers = mapMarkers,
            PendingDrivers = pendingDrivers,
            PendingVehicles = pendingVehicles
        };

        return View(vm);
    }
}
