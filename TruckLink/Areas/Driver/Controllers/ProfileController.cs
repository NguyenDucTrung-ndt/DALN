using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;

    public ProfileController(ApplicationDbContext dbContext, IFileStorageService fileStorageService)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Documents.Where(doc => doc.VehicleId == null).OrderByDescending(doc => doc.UploadedAt))
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        return View(MapToViewModel(driver));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DriverProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .Include(d => d.User)
            .Include(d => d.Documents.Where(doc => doc.VehicleId == null).OrderByDescending(doc => doc.UploadedAt))
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Email = driver.User.Email ?? string.Empty;
            model.CurrentAvatarUrl = driver.User.AvatarUrl;
            model.VerificationStatus = driver.VerificationStatus;
            model.RejectionReason = driver.RejectionReason;
            model.CompletedTripsCount = driver.CompletedTripsCount;
            model.AverageRating = driver.AverageRating;
            model.Documents = driver.Documents.ToList();
            return View("Index", model);
        }

        if (model.AvatarFile != null && model.AvatarFile.Length > 0)
        {
            try
            {
                var newAvatarUrl = await _fileStorageService.SavePublicImageAsync(model.AvatarFile, "avatars");
                _fileStorageService.DeleteFileIfExists(driver.User.AvatarUrl);
                driver.User.AvatarUrl = newAvatarUrl;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.AvatarFile), ex.Message);
                model.Email = driver.User.Email ?? string.Empty;
                model.CurrentAvatarUrl = driver.User.AvatarUrl;
                model.VerificationStatus = driver.VerificationStatus;
                model.RejectionReason = driver.RejectionReason;
                model.Documents = driver.Documents.ToList();
                return View("Index", model);
            }
        }

        driver.User.FullName = model.FullName.Trim();
        driver.User.PhoneNumber = model.PhoneNumber.Trim();
        driver.User.Address = model.Address?.Trim();
        driver.User.UpdatedAt = DateTime.UtcNow;

        driver.IdentityNumber = model.IdentityNumber?.Trim();
        driver.LicenseNumber = model.LicenseNumber?.Trim();
        driver.LicenseClass = model.LicenseClass?.Trim().ToUpperInvariant();
        driver.LicenseExpiryDate = model.LicenseExpiryDate;
        driver.YearsOfExperience = model.YearsOfExperience;
        driver.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật hồ sơ tài xế thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(DocumentType documentType, IFormFile? documentFile)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers.FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null)
        {
            return NotFound();
        }

        if (documentFile == null || documentFile.Length <= 0)
        {
            TempData["ErrorMessage"] = "Vui lòng chọn tệp giấy tờ hợp lệ (JPG, PNG, WEBP hoặc PDF, tối đa 5 MB).";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var stored = await _fileStorageService.SavePrivateDocumentAsync(documentFile, driver.Id);
            _dbContext.DriverDocuments.Add(new DriverDocument
            {
                DriverId = driver.Id,
                DocumentType = documentType,
                FilePath = stored.StoredPath,
                OriginalFileName = stored.OriginalFileName,
                ContentType = stored.ContentType,
                FileSizeBytes = stored.FileSizeBytes,
                Status = DocumentStatus.Pending,
                UploadedAt = DateTime.UtcNow
            });

            if (driver.VerificationStatus == AccountVerificationStatus.Rejected)
            {
                driver.VerificationStatus = AccountVerificationStatus.Pending;
                driver.RejectionReason = null;
                driver.UpdatedAt = DateTime.UtcNow;
            }

            await _dbContext.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã tải lên giấy tờ xác minh bảo mật và gửi chờ Quản trị viên kiểm duyệt.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private static DriverProfileViewModel MapToViewModel(Models.Entities.Driver driver) => new()
    {
        FullName = driver.User.FullName,
        Email = driver.User.Email ?? string.Empty,
        PhoneNumber = driver.User.PhoneNumber ?? string.Empty,
        Address = driver.User.Address,
        IdentityNumber = driver.IdentityNumber,
        LicenseNumber = driver.LicenseNumber,
        LicenseClass = driver.LicenseClass,
        LicenseExpiryDate = driver.LicenseExpiryDate,
        YearsOfExperience = driver.YearsOfExperience,
        CurrentAvatarUrl = driver.User.AvatarUrl,
        VerificationStatus = driver.VerificationStatus,
        RejectionReason = driver.RejectionReason,
        CompletedTripsCount = driver.CompletedTripsCount,
        AverageRating = driver.AverageRating,
        Documents = driver.Documents.ToList()
    };
}
