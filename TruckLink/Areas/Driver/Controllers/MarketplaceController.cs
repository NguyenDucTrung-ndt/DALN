using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Driver.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Driver.Controllers;

[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class MarketplaceController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IVehicleMatchingService _matchingService;

    public MarketplaceController(ApplicationDbContext dbContext, IVehicleMatchingService matchingService)
    {
        _dbContext = dbContext;
        _matchingService = matchingService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] MarketplaceFilterViewModel filter)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var verifiedVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => v.DriverId == driver.Id && !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Verified && v.IsAvailable)
            .OrderBy(v => v.LicensePlate)
            .ToListAsync();

        var query = _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredBodyType)
            .Where(s => s.Status == ShipmentStatus.Open);

        if (!string.IsNullOrWhiteSpace(filter.PickupProvince))
        {
            query = query.Where(s => s.PickupProvince == filter.PickupProvince);
        }

        if (!string.IsNullOrWhiteSpace(filter.DeliveryProvince))
        {
            query = query.Where(s => s.DeliveryProvince == filter.DeliveryProvince);
        }

        if (filter.VehicleTypeId.HasValue)
        {
            query = query.Where(s => s.Requirement != null && s.Requirement.RequiredVehicleTypeId == filter.VehicleTypeId.Value);
        }

        if (filter.BodyTypeId.HasValue)
        {
            query = query.Where(s => s.Requirement != null && s.Requirement.RequiredBodyTypeId == filter.BodyTypeId.Value);
        }

        if (filter.MinPayloadTons.HasValue)
        {
            query = query.Where(s => s.Requirement != null && s.Requirement.MinPayloadTons >= filter.MinPayloadTons.Value);
        }

        if (filter.MaxPayloadTons.HasValue)
        {
            query = query.Where(s => s.Requirement != null && s.Requirement.MinPayloadTons <= filter.MaxPayloadTons.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(s => s.OfferedPrice >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(s => s.OfferedPrice <= filter.MaxPrice.Value);
        }

        if (filter.PickupDate.HasValue)
        {
            var date = filter.PickupDate.Value.Date;
            var nextDay = date.AddDays(1);
            query = query.Where(s => s.PickupTime >= date && s.PickupTime < nextDay);
        }

        if (!string.IsNullOrWhiteSpace(filter.CargoType))
        {
            query = query.Where(s => s.CargoType == filter.CargoType);
        }

        if (filter.SelectedVehicleId.HasValue)
        {
            // Kiểm tra quyền sở hữu xe tại Backend; nếu xe không thuộc tài xế sẽ không khớp bản ghi nào.
            query = _matchingService.FilterCompatibleShipments(query, driver.Id, filter.SelectedVehicleId.Value);
        }
        else if (filter.OnlyCompatibleWithMyVehicles)
        {
            query = _matchingService.FilterCompatibleShipments(query, driver.Id);
        }

        query = filter.SortBy switch
        {
            "price_desc" => query.OrderByDescending(s => s.OfferedPrice),
            "price_asc" => query.OrderBy(s => s.OfferedPrice),
            "pickup_asc" => query.OrderBy(s => s.PickupTime),
            _ => query.OrderByDescending(s => s.CreatedAt)
        };

        filter.Page = Math.Max(1, filter.Page);
        filter.TotalCount = await query.CountAsync();
        filter.Items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        filter.DriverVerificationStatus = driver.VerificationStatus;
        filter.VerifiedVehicleCount = verifiedVehicles.Count;
        filter.MyVerifiedVehicles = verifiedVehicles.Select(v =>
            new SelectListItem($"{v.LicensePlate} ({v.VehicleType.Name} • {v.BodyType.Name} • {v.PayloadCapacityTons:0.##}T)", v.Id.ToString()));

        filter.Provinces = VietnamProvinces.All.Select(p => new SelectListItem(p, p));
        filter.CargoTypes = CargoTypes.All.Select(c => new SelectListItem(c, c));
        filter.VehicleTypes = await _dbContext.VehicleTypes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.DisplayOrder)
            .Select(t => new SelectListItem(t.Name, t.Id.ToString()))
            .ToListAsync();
        filter.BodyTypes = await _dbContext.VehicleBodyTypes
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToListAsync();

        return View(filter);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredBodyType)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        var driverVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Where(v => v.DriverId == driver.Id && !v.IsDeleted)
            .OrderByDescending(v => v.VerificationStatus == VehicleVerificationStatus.Verified)
            .ThenBy(v => v.LicensePlate)
            .ToListAsync();

        var compatibilityList = driverVehicles.Select(v =>
        {
            var match = shipment.Requirement != null
                ? _matchingService.CheckCompatibility(v, shipment.Requirement)
                : new VehicleMatchResult(false, new[] { "Chuyến hàng thiếu thông tin yêu cầu phương tiện." });

            return new DriverVehicleCompatibilityItem
            {
                Vehicle = v,
                IsCompatible = match.IsCompatible,
                MismatchReasons = match.MismatchReasons
            };
        }).ToList();

        var vm = new MarketplaceShipmentDetailsViewModel
        {
            Shipment = shipment,
            DriverVerificationStatus = driver.VerificationStatus,
            DriverIsActive = driver.User.IsActive,
            RowVersionBase64 = Convert.ToBase64String(shipment.RowVersion),
            DriverVehicles = compatibilityList
        };

        return View(vm);
    }
}
