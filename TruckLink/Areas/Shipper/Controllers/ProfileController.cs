using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Shipper.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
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
        var shipper = await _dbContext.Shippers
            .AsNoTracking()
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (shipper == null)
        {
            return NotFound();
        }

        return View(new ShipperProfileViewModel
        {
            FullName = shipper.User.FullName,
            Email = shipper.User.Email ?? string.Empty,
            CompanyName = shipper.CompanyName,
            ShipperType = shipper.ShipperType,
            TaxCode = shipper.TaxCode,
            ContactPhone = shipper.ContactPhone,
            BusinessAddress = shipper.BusinessAddress,
            CurrentAvatarUrl = shipper.User.AvatarUrl,
            VerificationStatus = shipper.VerificationStatus,
            RejectionReason = shipper.RejectionReason,
            AverageRating = shipper.AverageRating
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ShipperProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var shipper = await _dbContext.Shippers
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (shipper == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Email = shipper.User.Email ?? string.Empty;
            model.CurrentAvatarUrl = shipper.User.AvatarUrl;
            model.VerificationStatus = shipper.VerificationStatus;
            model.RejectionReason = shipper.RejectionReason;
            model.AverageRating = shipper.AverageRating;
            return View("Index", model);
        }

        if (model.AvatarFile != null && model.AvatarFile.Length > 0)
        {
            try
            {
                var newAvatarUrl = await _fileStorageService.SavePublicImageAsync(model.AvatarFile, "avatars");
                _fileStorageService.DeleteFileIfExists(shipper.User.AvatarUrl);
                shipper.User.AvatarUrl = newAvatarUrl;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.AvatarFile), ex.Message);
                model.Email = shipper.User.Email ?? string.Empty;
                model.CurrentAvatarUrl = shipper.User.AvatarUrl;
                return View("Index", model);
            }
        }

        shipper.User.FullName = model.FullName.Trim();
        shipper.User.PhoneNumber = model.ContactPhone.Trim();
        shipper.User.Address = model.BusinessAddress.Trim();
        shipper.User.UpdatedAt = DateTime.UtcNow;

        shipper.CompanyName = string.IsNullOrWhiteSpace(model.CompanyName) ? model.FullName.Trim() : model.CompanyName.Trim();
        shipper.ShipperType = model.ShipperType;
        shipper.TaxCode = model.TaxCode?.Trim();
        shipper.ContactPhone = model.ContactPhone.Trim();
        shipper.BusinessAddress = model.BusinessAddress.Trim();
        shipper.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật hồ sơ chủ hàng thành công.";
        return RedirectToAction(nameof(Index));
    }
}
