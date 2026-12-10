using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Shipper.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Helpers;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class ShipmentsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly IShipmentLifecycleService _lifecycleService;
    private readonly IPricingService _pricingService;
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ShipmentsController(
        ApplicationDbContext dbContext,
        IFileStorageService fileStorageService,
        IShipmentLifecycleService lifecycleService,
        IPricingService pricingService,
        INotificationService notificationService,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _lifecycleService = lifecycleService;
        _pricingService = pricingService;
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index([FromQuery] ShipperShipmentFilterViewModel model)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var query = _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.AssignedVehicle)
            .Where(s => s.ShipperId == shipper.Id);

        var normalizedFilter = model.Filter?.Trim().ToLowerInvariant();
        model.Filter = normalizedFilter;

        if (!string.IsNullOrEmpty(normalizedFilter))
        {
            query = normalizedFilter switch
            {
                "open" => query.Where(s => s.Status == ShipmentStatus.Open),
                "active" => query.Where(s => s.Status == ShipmentStatus.Assigned || s.Status == ShipmentStatus.GoingToPickup || s.Status == ShipmentStatus.PickedUp || s.Status == ShipmentStatus.InTransit || s.Status == ShipmentStatus.Delivered),
                "completed" => query.Where(s => s.Status == ShipmentStatus.Completed),
                "cancelled" => query.Where(s => s.Status == ShipmentStatus.Cancelled || s.Status == ShipmentStatus.Disputed),
                _ => query
            };
        }
        else if (model.Status.HasValue)
        {
            query = query.Where(s => s.Status == model.Status.Value);
        }

        if (model.FromDate.HasValue)
        {
            var from = model.FromDate.Value.Date;
            query = query.Where(s => s.CreatedAt >= from);
        }

        if (model.ToDate.HasValue)
        {
            var toExclusive = model.ToDate.Value.Date.AddDays(1);
            query = query.Where(s => s.CreatedAt < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(model.Keyword))
        {
            var kw = model.Keyword.Trim();
            query = query.Where(s => s.ShipmentCode.Contains(kw) || s.CargoName.Contains(kw));
        }

        model.Page = Math.Max(1, model.Page);
        model.TotalCount = await query.CountAsync();
        model.Items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((model.Page - 1) * model.PageSize)
            .Take(model.PageSize)
            .ToListAsync();

        if (model.Items.Count > 0)
        {
            var targetId = model.SelectedId.HasValue && model.Items.Any(s => s.Id == model.SelectedId.Value)
                ? model.SelectedId.Value
                : model.Items[0].Id;

            var selected = await _dbContext.Shipments
                .AsNoTracking()
                .Include(s => s.Requirement!)
                    .ThenInclude(r => r.RequiredVehicleType)
                .Include(s => s.Requirement!)
                    .ThenInclude(r => r.RequiredBodyType)
                .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt))
                    .ThenInclude(h => h.ChangedByUser)
                .Include(s => s.Reviews)
                .FirstOrDefaultAsync(s => s.Id == targetId && s.ShipperId == shipper.Id);

            if (selected != null)
            {
                // Chỉ nạp thông tin liên hệ tài xế sau khi chuyến đã được nhận thành công (BR-08)
                if (selected.AssignedDriverId.HasValue && selected.Status != ShipmentStatus.Open)
                {
                    selected.AssignedDriver = await _dbContext.Drivers
                        .AsNoTracking()
                        .Include(d => d.User)
                        .FirstOrDefaultAsync(d => d.Id == selected.AssignedDriverId.Value);

                    if (selected.AssignedVehicleId.HasValue)
                    {
                        selected.AssignedVehicle = await _dbContext.Vehicles
                            .AsNoTracking()
                            .Include(v => v.VehicleType)
                            .Include(v => v.BodyType)
                            .FirstOrDefaultAsync(v => v.Id == selected.AssignedVehicleId.Value);
                    }
                }

                model.SelectedShipment = selected;
                model.SelectedHasReviewed = selected.Reviews.Any(r => r.ReviewerUserId == shipper.UserId);
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new ShipmentFormViewModel();
        await PopulateSelectListsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ShipmentFormViewModel model)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        if (!shipper.User.IsActive || shipper.VerificationStatus == AccountVerificationStatus.Suspended)
        {
            TempData["ErrorMessage"] = "Tài khoản chủ hàng của bạn đang bị khóa, không thể đăng chuyến mới.";
            return RedirectToAction(nameof(Index));
        }

        var selectedType = await _dbContext.VehicleTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == model.RequiredVehicleTypeId && t.IsActive);
        if (selectedType == null)
        {
            ModelState.AddModelError(nameof(model.RequiredVehicleTypeId), "Loại xe yêu cầu không hợp lệ.");
        }

        if (model.RequiredBodyTypeId.HasValue &&
            !await _dbContext.VehicleBodyTypes.AnyAsync(b => b.Id == model.RequiredBodyTypeId.Value && b.IsActive))
        {
            ModelState.AddModelError(nameof(model.RequiredBodyTypeId), "Kiểu thùng yêu cầu không hợp lệ.");
        }

        if (selectedType != null && !selectedType.SupportsContainer)
        {
            model.RequiredContainerSizeFeet = null;
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync(model);
            return View(model);
        }

        string? cargoImageUrl = null;
        if (model.CargoImageFile != null && model.CargoImageFile.Length > 0)
        {
            try
            {
                cargoImageUrl = await _fileStorageService.SavePublicImageAsync(model.CargoImageFile, "cargo");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.CargoImageFile), ex.Message);
                await PopulateSelectListsAsync(model);
                return View(model);
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var hasBothCoords = model.PickupLatitude.HasValue && model.PickupLongitude.HasValue
                                && model.DeliveryLatitude.HasValue && model.DeliveryLongitude.HasValue;
            var resolvedDistanceKm = hasBothCoords
                ? (model.EstimatedDistanceKm.HasValue
                    ? Math.Round(model.EstimatedDistanceKm.Value, 1, MidpointRounding.AwayFromZero)
                    : (decimal?)MapHelper.CalculateDistanceKm(model.PickupLatitude, model.PickupLongitude, model.DeliveryLatitude, model.DeliveryLongitude))
                : null;
            var resolvedDurationMins = hasBothCoords ? model.EstimatedDurationMinutes : null;

            var priceQuote = await _pricingService.EstimatePriceAsync(
                model.RequiredVehicleTypeId,
                model.RequiredBodyTypeId,
                model.MinPayloadTons,
                resolvedDistanceKm);

            var shipment = new Shipment
            {
                ShipmentCode = $"TL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                ShipperId = shipper.Id,
                CargoName = model.CargoName.Trim(),
                CargoType = model.CargoType.Trim(),
                Description = model.Description?.Trim(),
                Quantity = model.Quantity,
                QuantityUnit = model.QuantityUnit?.Trim(),
                WeightTons = model.WeightTons,
                CargoDimensions = model.CargoDimensions?.Trim(),
                VolumeM3 = model.VolumeM3,
                CargoImageUrl = cargoImageUrl,
                PickupProvince = model.PickupProvince.Trim(),
                PickupAddress = model.PickupAddress.Trim(),
                PickupLatitude = model.PickupLatitude,
                PickupLongitude = model.PickupLongitude,
                DeliveryProvince = model.DeliveryProvince.Trim(),
                DeliveryAddress = model.DeliveryAddress.Trim(),
                DeliveryLatitude = model.DeliveryLatitude,
                DeliveryLongitude = model.DeliveryLongitude,
                EstimatedDistanceKm = resolvedDistanceKm,
                EstimatedDurationMinutes = resolvedDurationMins,
                PickupTime = model.PickupTime,
                ExpectedDeliveryTime = model.ExpectedDeliveryTime,
                OfferedPrice = model.OfferedPrice,
                QuotedPrice = priceQuote.HasRule ? priceQuote.EstimatedPrice : null,
                Notes = model.Notes?.Trim(),
                Status = ShipmentStatus.Open,
                CreatedAt = DateTime.UtcNow,
                Requirement = new ShipmentRequirement
                {
                    RequiredVehicleTypeId = model.RequiredVehicleTypeId,
                    RequiredBodyTypeId = model.RequiredBodyTypeId,
                    MinPayloadTons = model.MinPayloadTons,
                    RequiredContainerSizeFeet = model.RequiredContainerSizeFeet,
                    MinLengthMeters = model.MinLengthMeters,
                    MinWidthMeters = model.MinWidthMeters,
                    MinHeightMeters = model.MinHeightMeters,
                    MinVolumeM3 = model.MinVolumeM3,
                    SpecialRequirements = model.SpecialRequirements?.Trim()
                }
            };

            shipment.StatusHistories.Add(new ShipmentStatusHistory
            {
                ChangedByUserId = shipper.UserId,
                OldStatus = null,
                NewStatus = ShipmentStatus.Open,
                Note = "Khách hàng gửi đơn vận chuyển mới chờ Điều phối viên phân xe.",
                ChangedAt = DateTime.UtcNow
            });

            _dbContext.Shipments.Add(shipment);
            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            // Thông báo tới Điều phối viên & Quản trị viên công ty có đơn hàng mới cần phân xe
            var dispatchers = await _userManager.GetUsersInRoleAsync(AppRoles.Dispatcher);
            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            var staffUserIds = dispatchers.Concat(admins)
                .Where(u => u.IsActive && u.Id != shipper.UserId)
                .Select(u => u.Id)
                .Distinct()
                .ToList();

            if (staffUserIds.Count > 0)
            {
                await _notificationService.CreateBatchAsync(
                    staffUserIds,
                    $"Đơn vận chuyển mới chờ điều phối: {shipment.PickupProvince} → {shipment.DeliveryProvince}",
                    $"{shipment.CargoName} ({shipment.WeightTons:0.##} tấn) • Cước đề xuất {shipment.OfferedPrice:N0} VNĐ.",
                    NotificationType.NewShipment,
                    nameof(Shipment),
                    shipment.Id,
                    $"/Admin/Dispatch?selectedId={shipment.Id}");
            }

            TempData["SuccessMessage"] = $"Đã đăng chuyến hàng {shipment.ShipmentCode} thành công.";
            return RedirectToAction(nameof(Details), new { id = shipment.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            _fileStorageService.DeleteFileIfExists(cargoImageUrl);
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.ShipperId != shipper.Id)
        {
            return Forbid();
        }

        if (shipment.Status != ShipmentStatus.Open)
        {
            TempData["ErrorMessage"] = "Chuyến hàng đã có tài xế nhận hoặc đã đóng, không thể chỉnh sửa.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new ShipmentFormViewModel
        {
            Id = shipment.Id,
            CargoName = shipment.CargoName,
            CargoType = shipment.CargoType,
            Description = shipment.Description,
            Quantity = shipment.Quantity,
            QuantityUnit = shipment.QuantityUnit,
            WeightTons = shipment.WeightTons,
            CargoDimensions = shipment.CargoDimensions,
            VolumeM3 = shipment.VolumeM3,
            ExistingCargoImageUrl = shipment.CargoImageUrl,
            PickupProvince = shipment.PickupProvince,
            PickupAddress = shipment.PickupAddress,
            PickupLatitude = shipment.PickupLatitude,
            PickupLongitude = shipment.PickupLongitude,
            DeliveryProvince = shipment.DeliveryProvince,
            DeliveryAddress = shipment.DeliveryAddress,
            DeliveryLatitude = shipment.DeliveryLatitude,
            DeliveryLongitude = shipment.DeliveryLongitude,
            EstimatedDistanceKm = shipment.EstimatedDistanceKm,
            EstimatedDurationMinutes = shipment.EstimatedDurationMinutes,
            PickupTime = shipment.PickupTime,
            ExpectedDeliveryTime = shipment.ExpectedDeliveryTime,
            OfferedPrice = shipment.OfferedPrice,
            Notes = shipment.Notes,
            RequiredVehicleTypeId = shipment.Requirement?.RequiredVehicleTypeId ?? 0,
            RequiredBodyTypeId = shipment.Requirement?.RequiredBodyTypeId,
            MinPayloadTons = shipment.Requirement?.MinPayloadTons ?? 1,
            RequiredContainerSizeFeet = shipment.Requirement?.RequiredContainerSizeFeet,
            MinLengthMeters = shipment.Requirement?.MinLengthMeters,
            MinWidthMeters = shipment.Requirement?.MinWidthMeters,
            MinHeightMeters = shipment.Requirement?.MinHeightMeters,
            MinVolumeM3 = shipment.Requirement?.MinVolumeM3,
            SpecialRequirements = shipment.Requirement?.SpecialRequirements
        };

        await PopulateSelectListsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ShipmentFormViewModel model)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.Requirement)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.ShipperId != shipper.Id)
        {
            return Forbid();
        }

        if (shipment.Status != ShipmentStatus.Open)
        {
            TempData["ErrorMessage"] = "Không thể chỉnh sửa chuyến hàng sau khi đã có tài xế nhận hoặc đã kết thúc.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var selectedType = await _dbContext.VehicleTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == model.RequiredVehicleTypeId && t.IsActive);
        if (selectedType == null)
        {
            ModelState.AddModelError(nameof(model.RequiredVehicleTypeId), "Loại xe yêu cầu không hợp lệ.");
        }

        if (selectedType != null && !selectedType.SupportsContainer)
        {
            model.RequiredContainerSizeFeet = null;
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.ExistingCargoImageUrl = shipment.CargoImageUrl;
            await PopulateSelectListsAsync(model);
            return View(model);
        }

        if (model.CargoImageFile != null && model.CargoImageFile.Length > 0)
        {
            try
            {
                var newImg = await _fileStorageService.SavePublicImageAsync(model.CargoImageFile, "cargo");
                _fileStorageService.DeleteFileIfExists(shipment.CargoImageUrl);
                shipment.CargoImageUrl = newImg;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.CargoImageFile), ex.Message);
                model.Id = id;
                model.ExistingCargoImageUrl = shipment.CargoImageUrl;
                await PopulateSelectListsAsync(model);
                return View(model);
            }
        }

        shipment.CargoName = model.CargoName.Trim();
        shipment.CargoType = model.CargoType.Trim();
        shipment.Description = model.Description?.Trim();
        shipment.Quantity = model.Quantity;
        shipment.QuantityUnit = model.QuantityUnit?.Trim();
        shipment.WeightTons = model.WeightTons;
        shipment.CargoDimensions = model.CargoDimensions?.Trim();
        shipment.VolumeM3 = model.VolumeM3;
        shipment.PickupProvince = model.PickupProvince.Trim();
        shipment.PickupAddress = model.PickupAddress.Trim();
        shipment.PickupLatitude = model.PickupLatitude;
        shipment.PickupLongitude = model.PickupLongitude;
        shipment.DeliveryProvince = model.DeliveryProvince.Trim();
        shipment.DeliveryAddress = model.DeliveryAddress.Trim();
        shipment.DeliveryLatitude = model.DeliveryLatitude;
        shipment.DeliveryLongitude = model.DeliveryLongitude;
        var hasUpdatedCoords = model.PickupLatitude.HasValue && model.PickupLongitude.HasValue
                               && model.DeliveryLatitude.HasValue && model.DeliveryLongitude.HasValue;
        shipment.EstimatedDistanceKm = hasUpdatedCoords
            ? (model.EstimatedDistanceKm.HasValue
                ? Math.Round(model.EstimatedDistanceKm.Value, 1, MidpointRounding.AwayFromZero)
                : (decimal?)MapHelper.CalculateDistanceKm(model.PickupLatitude, model.PickupLongitude, model.DeliveryLatitude, model.DeliveryLongitude))
            : null;
        shipment.EstimatedDurationMinutes = hasUpdatedCoords ? model.EstimatedDurationMinutes : null;
        shipment.PickupTime = model.PickupTime;
        shipment.ExpectedDeliveryTime = model.ExpectedDeliveryTime;
        shipment.OfferedPrice = model.OfferedPrice;
        shipment.Notes = model.Notes?.Trim();
        shipment.UpdatedAt = DateTime.UtcNow;

        if (shipment.Requirement != null)
        {
            shipment.Requirement.RequiredVehicleTypeId = model.RequiredVehicleTypeId;
            shipment.Requirement.RequiredBodyTypeId = model.RequiredBodyTypeId;
            shipment.Requirement.MinPayloadTons = model.MinPayloadTons;
            shipment.Requirement.RequiredContainerSizeFeet = model.RequiredContainerSizeFeet;
            shipment.Requirement.MinLengthMeters = model.MinLengthMeters;
            shipment.Requirement.MinWidthMeters = model.MinWidthMeters;
            shipment.Requirement.MinHeightMeters = model.MinHeightMeters;
            shipment.Requirement.MinVolumeM3 = model.MinVolumeM3;
            shipment.Requirement.SpecialRequirements = model.SpecialRequirements?.Trim();
        }

        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã cập nhật thông tin chuyến {shipment.ShipmentCode}.";
        return RedirectToAction(nameof(Details), new { id = shipment.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt))
                .ThenInclude(h => h.ChangedByUser)
            .Include(s => s.Reviews)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.ShipperId != shipper.Id)
        {
            return Forbid();
        }

        // Chỉ nạp thông tin liên hệ tài xế sau khi chuyến đã được nhận thành công (BR-08)
        if (shipment.AssignedDriverId.HasValue &&
            shipment.Status != ShipmentStatus.Open)
        {
            shipment.AssignedDriver = await _dbContext.Drivers
                .AsNoTracking()
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == shipment.AssignedDriverId.Value);

            if (shipment.AssignedVehicleId.HasValue)
            {
                shipment.AssignedVehicle = await _dbContext.Vehicles
                    .AsNoTracking()
                    .Include(v => v.VehicleType)
                    .Include(v => v.BodyType)
                    .FirstOrDefaultAsync(v => v.Id == shipment.AssignedVehicleId.Value);
            }
        }

        ViewBag.HasReviewed = shipment.Reviews.Any(r => r.ReviewerUserId == shipper.UserId);
        return View(shipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmCompleted(int id, string? note)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _lifecycleService.ShipperConfirmCompletedAsync(id, userId, note);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? cancellationReason)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.Bookings)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.ShipperId != shipper.Id)
        {
            return Forbid();
        }

        if (shipment.Status != ShipmentStatus.Open && shipment.Status != ShipmentStatus.Assigned)
        {
            TempData["ErrorMessage"] = "Chỉ có thể hủy chuyến khi đang tìm tài xế hoặc tài xế chưa bắt đầu đi lấy hàng.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (string.IsNullOrWhiteSpace(cancellationReason))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập lý do hủy chuyến.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var oldStatus = shipment.Status;
        var reason = cancellationReason.Trim();

        shipment.Status = ShipmentStatus.Cancelled;
        shipment.CancellationReason = reason;
        shipment.CancelledByUserId = shipper.UserId;
        shipment.CancelledAt = DateTime.UtcNow;
        shipment.UpdatedAt = DateTime.UtcNow;

        foreach (var activeBooking in shipment.Bookings.Where(b => b.Status == BookingStatus.Active))
        {
            activeBooking.Status = BookingStatus.Cancelled;
            activeBooking.CancelledAt = DateTime.UtcNow;
            activeBooking.CancellationReason = reason;
        }

        if (shipment.AssignedVehicle != null && shipment.AssignedVehicle.OperationalStatus == VehicleOperationalStatus.OnTrip)
        {
            shipment.AssignedVehicle.OperationalStatus = VehicleOperationalStatus.Ready;
            shipment.AssignedVehicle.UpdatedAt = DateTime.UtcNow;
        }

        if (shipment.AssignedDriver != null && shipment.AssignedDriver.AvailabilityStatus == DriverAvailabilityStatus.OnTrip)
        {
            shipment.AssignedDriver.AvailabilityStatus = DriverAvailabilityStatus.Available;
            shipment.AssignedDriver.UpdatedAt = DateTime.UtcNow;
        }

        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = shipper.UserId,
            OldStatus = oldStatus,
            NewStatus = ShipmentStatus.Cancelled,
            Note = $"Chủ hàng hủy chuyến: {reason}",
            ChangedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = $"Đã hủy chuyến {shipment.ShipmentCode}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Waybill(int id)
    {
        var shipper = await GetCurrentShipperAsync();
        if (shipper == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.VehicleType)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.BodyType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.ShipperId != shipper.Id)
        {
            return Forbid();
        }

        ViewBag.BackUrl = Url.Action(nameof(Index), new { selectedId = shipment.Id });
        return View("~/Views/Shared/Waybill.cshtml", shipment);
    }

    private async Task<Models.Entities.Shipper?> GetCurrentShipperAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _dbContext.Shippers
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);
    }

    private async Task PopulateSelectListsAsync(ShipmentFormViewModel model)
    {
        var types = await _dbContext.VehicleTypes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.DisplayOrder)
            .ToListAsync();

        var bodyTypes = await _dbContext.VehicleBodyTypes
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync();

        model.VehicleTypes = types.Select(t => new SelectListItem(t.Name, t.Id.ToString()));
        model.BodyTypes = bodyTypes.Select(b => new SelectListItem(b.Name, b.Id.ToString()));
        model.Provinces = VietnamProvinces.All.Select(p => new SelectListItem(p, p));
        model.CargoTypesList = CargoTypes.All.Select(c => new SelectListItem(c, c));
        model.ContainerSupportingTypeIds = types.Where(t => t.SupportsContainer).Select(t => t.Id).ToList();
    }
}
