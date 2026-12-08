using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Driver.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Driver.Controllers;

[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class VehiclesController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;

    public VehiclesController(ApplicationDbContext dbContext, IFileStorageService fileStorageService)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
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

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new VehicleFormViewModel();
        await PopulateCatalogsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleFormViewModel model)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var normalizedPlate = NormalizePlate(model.LicensePlate);
        if (await _dbContext.Vehicles.AnyAsync(v => !v.IsDeleted && v.LicensePlate == normalizedPlate))
        {
            ModelState.AddModelError(nameof(model.LicensePlate), $"Biển số xe '{normalizedPlate}' đã được đăng ký trong hệ thống.");
        }

        var selectedType = await _dbContext.VehicleTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == model.VehicleTypeId && t.IsActive);
        if (selectedType == null)
        {
            ModelState.AddModelError(nameof(model.VehicleTypeId), "Loại phương tiện không hợp lệ.");
        }

        if (!await _dbContext.VehicleBodyTypes.AnyAsync(b => b.Id == model.BodyTypeId && b.IsActive))
        {
            ModelState.AddModelError(nameof(model.BodyTypeId), "Kiểu thùng xe không hợp lệ.");
        }

        if (selectedType != null && !selectedType.SupportsContainer)
        {
            model.ContainerSizeFeet = null;
        }

        if (!ModelState.IsValid)
        {
            await PopulateCatalogsAsync(model);
            return View(model);
        }

        var vehicle = new Vehicle
        {
            DriverId = driver.Id,
            LicensePlate = normalizedPlate,
            VehicleTypeId = model.VehicleTypeId,
            BodyTypeId = model.BodyTypeId,
            LoadCapacityId = model.LoadCapacityId,
            PayloadCapacityTons = model.PayloadCapacityTons,
            ContainerSizeFeet = model.ContainerSizeFeet,
            LengthMeters = model.LengthMeters,
            WidthMeters = model.WidthMeters,
            HeightMeters = model.HeightMeters,
            CargoVolumeM3 = model.CargoVolumeM3 ?? ComputeVolume(model.LengthMeters, model.WidthMeters, model.HeightMeters),
            Brand = model.Brand?.Trim(),
            ManufactureYear = model.ManufactureYear,
            InspectionExpiryDate = model.InspectionExpiryDate,
            VerificationStatus = VehicleVerificationStatus.Pending,
            IsAvailable = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            if (model.VehicleImageFile != null && model.VehicleImageFile.Length > 0)
            {
                vehicle.VehicleImageUrl = await _fileStorageService.SavePublicImageAsync(model.VehicleImageFile, "vehicles");
            }

            if (model.RegistrationCertFile != null && model.RegistrationCertFile.Length > 0)
            {
                var regStored = await _fileStorageService.SavePrivateDocumentAsync(model.RegistrationCertFile, driver.Id);
                vehicle.RegistrationCertUrl = regStored.StoredPath;
                vehicle.Documents.Add(new DriverDocument
                {
                    DriverId = driver.Id,
                    DocumentType = DocumentType.VehicleRegistration,
                    FilePath = regStored.StoredPath,
                    OriginalFileName = regStored.OriginalFileName,
                    ContentType = regStored.ContentType,
                    FileSizeBytes = regStored.FileSizeBytes,
                    Status = DocumentStatus.Pending,
                    UploadedAt = DateTime.UtcNow
                });
            }

            if (model.InspectionCertFile != null && model.InspectionCertFile.Length > 0)
            {
                var inspStored = await _fileStorageService.SavePrivateDocumentAsync(model.InspectionCertFile, driver.Id);
                vehicle.InspectionCertUrl = inspStored.StoredPath;
                vehicle.Documents.Add(new DriverDocument
                {
                    DriverId = driver.Id,
                    DocumentType = DocumentType.VehicleInspection,
                    FilePath = inspStored.StoredPath,
                    OriginalFileName = inspStored.OriginalFileName,
                    ContentType = inspStored.ContentType,
                    FileSizeBytes = inspStored.FileSizeBytes,
                    Status = DocumentStatus.Pending,
                    UploadedAt = DateTime.UtcNow
                });
            }
        }
        catch (InvalidOperationException ex)
        {
            _fileStorageService.DeleteFileIfExists(vehicle.VehicleImageUrl);
            _fileStorageService.DeleteFileIfExists(vehicle.RegistrationCertUrl);
            _fileStorageService.DeleteFileIfExists(vehicle.InspectionCertUrl);
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateCatalogsAsync(model);
            return View(model);
        }

        _dbContext.Vehicles.Add(vehicle);
        await _dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã thêm phương tiện {vehicle.LicensePlate} và gửi chờ Quản trị viên kiểm duyệt.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        var vm = new VehicleFormViewModel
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
            CargoVolumeM3 = vehicle.CargoVolumeM3,
            Brand = vehicle.Brand,
            ManufactureYear = vehicle.ManufactureYear,
            InspectionExpiryDate = vehicle.InspectionExpiryDate,
            ExistingVehicleImageUrl = vehicle.VehicleImageUrl,
            HasExistingRegistrationCert = !string.IsNullOrWhiteSpace(vehicle.RegistrationCertUrl),
            HasExistingInspectionCert = !string.IsNullOrWhiteSpace(vehicle.InspectionCertUrl),
            VerificationStatus = vehicle.VerificationStatus
        };

        await PopulateCatalogsAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VehicleFormViewModel model)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        if (vehicle.VerificationStatus == VehicleVerificationStatus.Locked)
        {
            TempData["ErrorMessage"] = "Phương tiện đang bị khóa bởi Quản trị viên, không thể chỉnh sửa.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedPlate = NormalizePlate(model.LicensePlate);
        if (await _dbContext.Vehicles.AnyAsync(v => !v.IsDeleted && v.Id != id && v.LicensePlate == normalizedPlate))
        {
            ModelState.AddModelError(nameof(model.LicensePlate), $"Biển số xe '{normalizedPlate}' đã được đăng ký cho phương tiện khác.");
        }

        var selectedType = await _dbContext.VehicleTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == model.VehicleTypeId && t.IsActive);
        if (selectedType == null)
        {
            ModelState.AddModelError(nameof(model.VehicleTypeId), "Loại phương tiện không hợp lệ.");
        }

        if (selectedType != null && !selectedType.SupportsContainer)
        {
            model.ContainerSizeFeet = null;
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.ExistingVehicleImageUrl = vehicle.VehicleImageUrl;
            model.HasExistingRegistrationCert = !string.IsNullOrWhiteSpace(vehicle.RegistrationCertUrl);
            model.HasExistingInspectionCert = !string.IsNullOrWhiteSpace(vehicle.InspectionCertUrl);
            model.VerificationStatus = vehicle.VerificationStatus;
            await PopulateCatalogsAsync(model);
            return View(model);
        }

        var coreSpecsChanged =
            vehicle.LicensePlate != normalizedPlate ||
            vehicle.VehicleTypeId != model.VehicleTypeId ||
            vehicle.BodyTypeId != model.BodyTypeId ||
            vehicle.PayloadCapacityTons != model.PayloadCapacityTons ||
            vehicle.ContainerSizeFeet != model.ContainerSizeFeet ||
            (model.RegistrationCertFile != null && model.RegistrationCertFile.Length > 0) ||
            (model.InspectionCertFile != null && model.InspectionCertFile.Length > 0);

        try
        {
            if (model.VehicleImageFile != null && model.VehicleImageFile.Length > 0)
            {
                var newImg = await _fileStorageService.SavePublicImageAsync(model.VehicleImageFile, "vehicles");
                _fileStorageService.DeleteFileIfExists(vehicle.VehicleImageUrl);
                vehicle.VehicleImageUrl = newImg;
            }

            if (model.RegistrationCertFile != null && model.RegistrationCertFile.Length > 0)
            {
                var regStored = await _fileStorageService.SavePrivateDocumentAsync(model.RegistrationCertFile, driver.Id);
                _fileStorageService.DeleteFileIfExists(vehicle.RegistrationCertUrl);
                vehicle.RegistrationCertUrl = regStored.StoredPath;
                _dbContext.DriverDocuments.Add(new DriverDocument
                {
                    DriverId = driver.Id,
                    VehicleId = vehicle.Id,
                    DocumentType = DocumentType.VehicleRegistration,
                    FilePath = regStored.StoredPath,
                    OriginalFileName = regStored.OriginalFileName,
                    ContentType = regStored.ContentType,
                    FileSizeBytes = regStored.FileSizeBytes,
                    Status = DocumentStatus.Pending,
                    UploadedAt = DateTime.UtcNow
                });
            }

            if (model.InspectionCertFile != null && model.InspectionCertFile.Length > 0)
            {
                var inspStored = await _fileStorageService.SavePrivateDocumentAsync(model.InspectionCertFile, driver.Id);
                _fileStorageService.DeleteFileIfExists(vehicle.InspectionCertUrl);
                vehicle.InspectionCertUrl = inspStored.StoredPath;
                _dbContext.DriverDocuments.Add(new DriverDocument
                {
                    DriverId = driver.Id,
                    VehicleId = vehicle.Id,
                    DocumentType = DocumentType.VehicleInspection,
                    FilePath = inspStored.StoredPath,
                    OriginalFileName = inspStored.OriginalFileName,
                    ContentType = inspStored.ContentType,
                    FileSizeBytes = inspStored.FileSizeBytes,
                    Status = DocumentStatus.Pending,
                    UploadedAt = DateTime.UtcNow
                });
            }
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.Id = id;
            model.ExistingVehicleImageUrl = vehicle.VehicleImageUrl;
            model.HasExistingRegistrationCert = !string.IsNullOrWhiteSpace(vehicle.RegistrationCertUrl);
            model.HasExistingInspectionCert = !string.IsNullOrWhiteSpace(vehicle.InspectionCertUrl);
            await PopulateCatalogsAsync(model);
            return View(model);
        }

        vehicle.LicensePlate = normalizedPlate;
        vehicle.VehicleTypeId = model.VehicleTypeId;
        vehicle.BodyTypeId = model.BodyTypeId;
        vehicle.LoadCapacityId = model.LoadCapacityId;
        vehicle.PayloadCapacityTons = model.PayloadCapacityTons;
        vehicle.ContainerSizeFeet = model.ContainerSizeFeet;
        vehicle.LengthMeters = model.LengthMeters;
        vehicle.WidthMeters = model.WidthMeters;
        vehicle.HeightMeters = model.HeightMeters;
        vehicle.CargoVolumeM3 = model.CargoVolumeM3 ?? ComputeVolume(model.LengthMeters, model.WidthMeters, model.HeightMeters);
        vehicle.Brand = model.Brand?.Trim();
        vehicle.ManufactureYear = model.ManufactureYear;
        vehicle.InspectionExpiryDate = model.InspectionExpiryDate;
        vehicle.UpdatedAt = DateTime.UtcNow;

        if (coreSpecsChanged || vehicle.VerificationStatus == VehicleVerificationStatus.Rejected)
        {
            vehicle.VerificationStatus = VehicleVerificationStatus.Pending;
            vehicle.RejectionReason = null;
        }

        await _dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = coreSpecsChanged
            ? $"Đã cập nhật phương tiện {vehicle.LicensePlate}. Do thông số kỹ thuật hoặc giấy tờ thay đổi, xe đã chuyển sang trạng thái Chờ xác minh lại."
            : $"Đã cập nhật phương tiện {vehicle.LicensePlate} thành công.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        var hasActiveBooking = await _dbContext.Bookings
            .AnyAsync(b => b.VehicleId == vehicle.Id && b.Status == BookingStatus.Active);

        if (hasActiveBooking)
        {
            TempData["ErrorMessage"] = "Không thể xóa phương tiện đang thực hiện chuyến hàng.";
            return RedirectToAction(nameof(Index));
        }

        vehicle.IsDeleted = true;
        vehicle.IsAvailable = false;
        vehicle.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã xóa phương tiện {vehicle.LicensePlate} khỏi danh sách hoạt động.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailability(int id)
    {
        var driver = await GetCurrentDriverAsync();
        if (driver == null)
        {
            return NotFound();
        }

        var vehicle = await _dbContext.Vehicles.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null)
        {
            return NotFound();
        }

        if (vehicle.DriverId != driver.Id)
        {
            return Forbid();
        }

        vehicle.IsAvailable = !vehicle.IsAvailable;
        vehicle.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = vehicle.IsAvailable
            ? $"Xe {vehicle.LicensePlate} đã bật trạng thái Sẵn sàng."
            : $"Xe {vehicle.LicensePlate} đã tạm nghỉ nhận chuyến.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<Models.Entities.Driver?> GetCurrentDriverAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _dbContext.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
    }

    private async Task PopulateCatalogsAsync(VehicleFormViewModel model)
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

        var capacities = await _dbContext.LoadCapacities
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        model.VehicleTypes = types.Select(t => new SelectListItem(t.Name, t.Id.ToString()));
        model.BodyTypes = bodyTypes.Select(b => new SelectListItem(b.Name, b.Id.ToString()));
        model.LoadCapacities = capacities.Select(c => new SelectListItem(c.Label, c.Id.ToString()));
        model.ContainerSupportingTypeIds = types.Where(t => t.SupportsContainer).Select(t => t.Id).ToList();
    }

    private static string NormalizePlate(string plate) =>
        string.IsNullOrWhiteSpace(plate) ? string.Empty : plate.Trim().ToUpperInvariant().Replace(" ", "");

    private static decimal? ComputeVolume(decimal? l, decimal? w, decimal? h) =>
        l.HasValue && w.HasValue && h.HasValue ? Math.Round(l.Value * w.Value * h.Value, 2) : null;
}
