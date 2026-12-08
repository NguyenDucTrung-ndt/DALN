using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.Admin)]
public class VehicleCatalogController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public VehicleCatalogController(ApplicationDbContext dbContext, IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new VehicleCatalogIndexViewModel
        {
            VehicleTypes = await _dbContext.VehicleTypes.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(),
            BodyTypes = await _dbContext.VehicleBodyTypes.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(),
            LoadCapacities = await _dbContext.LoadCapacities.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVehicleType(string code, string name, bool supportsContainer, string? description)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ mã và tên loại xe.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        if (await _dbContext.VehicleTypes.AnyAsync(t => t.Code == normalizedCode))
        {
            TempData["ErrorMessage"] = $"Mã loại xe '{normalizedCode}' đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        var maxOrder = await _dbContext.VehicleTypes.Select(t => (int?)t.DisplayOrder).MaxAsync() ?? 0;
        var entity = new VehicleType
        {
            Code = normalizedCode,
            Name = name.Trim(),
            SupportsContainer = supportsContainer,
            Description = description?.Trim(),
            IsActive = true,
            DisplayOrder = maxOrder + 1
        };

        _dbContext.VehicleTypes.Add(entity);
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            "AddVehicleType", "VehicleType", entity.Id.ToString(),
            null, $"{entity.Code}: {entity.Name}", "Thêm danh mục loại xe",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã thêm loại phương tiện '{entity.Name}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVehicleType(int id)
    {
        var item = await _dbContext.VehicleTypes.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        item.IsActive = !item.IsActive;
        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái '{item.Name}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBodyType(string code, string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ mã và tên kiểu thùng.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        if (await _dbContext.VehicleBodyTypes.AnyAsync(b => b.Code == normalizedCode))
        {
            TempData["ErrorMessage"] = $"Mã kiểu thùng '{normalizedCode}' đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        var maxOrder = await _dbContext.VehicleBodyTypes.Select(b => (int?)b.DisplayOrder).MaxAsync() ?? 0;
        var entity = new VehicleBodyType
        {
            Code = normalizedCode,
            Name = name.Trim(),
            Description = description?.Trim(),
            IsActive = true,
            DisplayOrder = maxOrder + 1
        };

        _dbContext.VehicleBodyTypes.Add(entity);
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            "AddBodyType", "VehicleBodyType", entity.Id.ToString(),
            null, $"{entity.Code}: {entity.Name}", "Thêm danh mục kiểu thùng",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã thêm kiểu thùng '{entity.Name}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleBodyType(int id)
    {
        var item = await _dbContext.VehicleBodyTypes.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        item.IsActive = !item.IsActive;
        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái '{item.Name}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLoadCapacity(string label, decimal weightTons)
    {
        if (string.IsNullOrWhiteSpace(label) || weightTons <= 0)
        {
            TempData["ErrorMessage"] = "Vui lòng nhập nhãn hiển thị và giá trị tấn > 0.";
            return RedirectToAction(nameof(Index));
        }

        if (await _dbContext.LoadCapacities.AnyAsync(c => c.WeightTons == weightTons))
        {
            TempData["ErrorMessage"] = $"Mức tải trọng {weightTons:0.##} tấn đã tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        var maxOrder = await _dbContext.LoadCapacities.Select(c => (int?)c.DisplayOrder).MaxAsync() ?? 0;
        var entity = new LoadCapacity
        {
            Label = label.Trim(),
            WeightTons = weightTons,
            IsActive = true,
            DisplayOrder = maxOrder + 1
        };

        _dbContext.LoadCapacities.Add(entity);
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            "AddLoadCapacity", "LoadCapacity", entity.Id.ToString(),
            null, $"{entity.Label} ({entity.WeightTons}T)", "Thêm mức tải trọng",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã thêm mức tải trọng '{entity.Label}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLoadCapacity(int id)
    {
        var item = await _dbContext.LoadCapacities.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        item.IsActive = !item.IsActive;
        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái '{item.Label}'.";
        return RedirectToAction(nameof(Index));
    }
}
