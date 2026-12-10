using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public class DispatchController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDispatchService _dispatchService;

    public DispatchController(ApplicationDbContext dbContext, IDispatchService dispatchService)
    {
        _dbContext = dbContext;
        _dispatchService = dispatchService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? selectedId = null, string? province = null)
    {
        var openQuery = _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .Where(s => s.Status == ShipmentStatus.Open);

        if (!string.IsNullOrWhiteSpace(province))
        {
            openQuery = openQuery.Where(s => s.PickupProvince == province || s.DeliveryProvince == province);
        }

        var openShipments = await openQuery
            .OrderBy(s => s.PickupTime)
            .ToListAsync();

        var targetId = selectedId.HasValue && openShipments.Any(s => s.Id == selectedId.Value)
            ? selectedId.Value
            : openShipments.FirstOrDefault()?.Id;

        Shipment? selectedShipment = null;
        string? rowVersionBase64 = null;
        IReadOnlyList<DispatchVehicleCandidate> vehicleCandidates = Array.Empty<DispatchVehicleCandidate>();
        IReadOnlyList<DispatchDriverCandidate> driverCandidates = Array.Empty<DispatchDriverCandidate>();

        if (targetId.HasValue)
        {
            var candidates = await _dispatchService.GetEligibleCandidatesAsync(targetId.Value);
            if (candidates.Found && candidates.Shipment != null)
            {
                selectedShipment = candidates.Shipment;
                rowVersionBase64 = Convert.ToBase64String(selectedShipment.RowVersion);
                vehicleCandidates = candidates.Vehicles;
                driverCandidates = candidates.Drivers;
            }
        }

        return View(new AdminDispatchViewModel
        {
            ProvinceFilter = province,
            SelectedId = targetId,
            OpenShipments = openShipments,
            SelectedShipment = selectedShipment,
            RowVersionBase64 = rowVersionBase64,
            VehicleCandidates = vehicleCandidates,
            DriverCandidates = driverCandidates
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
        int shipmentId,
        int vehicleId,
        int driverId,
        decimal? finalPrice,
        string? dispatchNote,
        string? rowVersionBase64)
    {
        var dispatcherUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(dispatcherUserId))
        {
            return Challenge();
        }

        byte[]? rowVersion = null;
        if (!string.IsNullOrWhiteSpace(rowVersionBase64))
        {
            try
            {
                rowVersion = Convert.FromBase64String(rowVersionBase64);
            }
            catch (FormatException)
            {
                TempData["ErrorMessage"] = "Phiên dữ liệu đơn hàng không hợp lệ. Vui lòng thử lại.";
                return RedirectToAction(nameof(Index), new { selectedId = shipmentId });
            }
        }

        var result = await _dispatchService.AssignShipmentAsync(
            shipmentId, vehicleId, driverId, finalPrice, dispatcherUserId, dispatchNote, rowVersion);

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return result.Succeeded
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Index), new { selectedId = shipmentId });
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(DateOnly? startDate = null, string? depot = null, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var start = startDate ?? DateOnly.FromDateTime(DateTime.Today);
        var days = Enumerable.Range(0, 7).Select(i => start.AddDays(i)).ToList();
        var windowStart = start.ToDateTime(TimeOnly.MinValue);
        var windowEnd = start.AddDays(7).ToDateTime(TimeOnly.MinValue);

        var vehicleQuery = _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.Driver!).ThenInclude(d => d.User)
            .Where(v => !v.IsDeleted);

        if (!string.IsNullOrWhiteSpace(depot))
        {
            vehicleQuery = vehicleQuery.Where(v => v.HomeDepot == depot);
        }

        var totalVehicles = await vehicleQuery.CountAsync();
        var vehicles = await vehicleQuery
            .OrderBy(v => v.HomeDepot)
            .ThenBy(v => v.LicensePlate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var vehicleIds = vehicles.Select(v => v.Id).ToList();
        var shipments = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.AssignedVehicleId.HasValue &&
                        vehicleIds.Contains(s.AssignedVehicleId.Value) &&
                        s.Status != ShipmentStatus.Cancelled &&
                        s.PickupTime < windowEnd &&
                        s.ExpectedDeliveryTime > windowStart)
            .ToListAsync();

        var rows = vehicles.Select(v =>
        {
            var dict = new Dictionary<DateOnly, List<Shipment>>();
            foreach (var d in days)
            {
                var dStart = d.ToDateTime(TimeOnly.MinValue);
                var dEnd = d.AddDays(1).ToDateTime(TimeOnly.MinValue);
                dict[d] = shipments
                    .Where(s => s.AssignedVehicleId == v.Id && s.PickupTime < dEnd && s.ExpectedDeliveryTime > dStart)
                    .ToList();
            }
            return new AdminScheduleRow { Vehicle = v, TripsByDay = dict };
        }).ToList();

        return View(new AdminScheduleViewModel
        {
            StartDate = start,
            DepotFilter = depot,
            Page = page,
            TotalPages = Math.Max(1, (int)Math.Ceiling((double)totalVehicles / pageSize)),
            TotalVehicles = totalVehicles,
            Days = days,
            Rows = rows
        });
    }
}
