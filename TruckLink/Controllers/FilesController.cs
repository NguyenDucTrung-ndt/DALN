using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Services.Interfaces;

namespace TruckLink.Controllers;

/// <summary>
/// Controller bảo vệ tải xuống/xem giấy tờ pháp lý nhạy cảm của Tài xế và Phương tiện.
/// Chỉ chủ sở hữu hoặc Admin mới được phép truy cập.
/// </summary>
[Authorize]
public class FilesController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;

    public FilesController(ApplicationDbContext dbContext, IFileStorageService fileStorageService)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
    }

    [HttpGet]
    public async Task<IActionResult> Document(int id)
    {
        var doc = await _dbContext.DriverDocuments
            .AsNoTracking()
            .Include(d => d.Driver)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doc == null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Dispatcher);
        if (!isStaff && doc.Driver.UserId != currentUserId)
        {
            return Forbid();
        }

        var fullPath = _fileStorageService.ResolvePrivateFilePath(doc.FilePath);
        if (fullPath == null)
        {
            return NotFound();
        }

        return PhysicalFile(fullPath, doc.ContentType);
    }

    [HttpGet]
    public async Task<IActionResult> VehicleCert(int vehicleId, string certType)
    {
        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.Driver)
            .FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted);

        if (vehicle == null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isStaff = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Dispatcher);
        if (!isStaff && vehicle.Driver?.UserId != currentUserId)
        {
            return Forbid();
        }

        var storedPath = certType?.ToLowerInvariant() switch
        {
            "registration" => vehicle.RegistrationCertUrl,
            "inspection" => vehicle.InspectionCertUrl,
            _ => null
        };

        if (string.IsNullOrWhiteSpace(storedPath))
        {
            return NotFound();
        }

        var fullPath = _fileStorageService.ResolvePrivateFilePath(storedPath);
        if (fullPath == null)
        {
            return NotFound();
        }

        var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        return PhysicalFile(fullPath, contentType);
    }
}
