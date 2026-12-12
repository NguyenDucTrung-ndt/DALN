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
public class TripsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IDispatchService _dispatchService;
    private readonly IShipmentLifecycleService _lifecycleService;
    private readonly IFileStorageService _fileStorageService;
    private readonly INotificationService _notificationService;

    public TripsController(
        ApplicationDbContext dbContext,
        IDispatchService dispatchService,
        IShipmentLifecycleService lifecycleService,
        IFileStorageService fileStorageService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _dispatchService = dispatchService;
        _lifecycleService = lifecycleService;
        _fileStorageService = fileStorageService;
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] string? filter = null, [FromQuery] int? selectedId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var normalizedFilter = filter?.Trim().ToLowerInvariant();
        var query = _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Shipment)
                .ThenInclude(s => s.Shipper)
                    .ThenInclude(sh => sh.User)
            .Include(b => b.Vehicle)
                .ThenInclude(v => v.VehicleType)
            .Where(b => b.DriverId == driver.Id);

        query = normalizedFilter switch
        {
            "pickup" => query.Where(b => b.Shipment.Status == ShipmentStatus.Assigned || b.Shipment.Status == ShipmentStatus.GoingToPickup),
            "in_transit" => query.Where(b => b.Shipment.Status == ShipmentStatus.PickedUp || b.Shipment.Status == ShipmentStatus.InTransit || b.Shipment.Status == ShipmentStatus.Delivered),
            "completed" => query.Where(b => b.Shipment.Status == ShipmentStatus.Completed),
            "cancelled" => query.Where(b => b.Shipment.Status == ShipmentStatus.Cancelled || b.Shipment.Status == ShipmentStatus.Disputed),
            _ => query
        };

        var bookings = await query
            .OrderByDescending(b => b.BookedAt)
            .ToListAsync();

        Shipment? selectedShipment = null;
        if (bookings.Count > 0)
        {
            var targetShipmentId = selectedId.HasValue && bookings.Any(b => b.ShipmentId == selectedId.Value)
                ? selectedId.Value
                : bookings[0].ShipmentId;

            selectedShipment = await _dbContext.Shipments
                .AsNoTracking()
                .Include(s => s.Shipper).ThenInclude(sh => sh.User)
                .Include(s => s.AssignedVehicle!).ThenInclude(v => v.VehicleType)
                .Include(s => s.AssignedVehicle!).ThenInclude(v => v.BodyType)
                .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
                .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
                .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt))
                .Include(s => s.Bookings.OrderByDescending(b => b.BookedAt))
                .Include(s => s.Expenses.OrderByDescending(e => e.ExpenseDate))
                .Include(s => s.Invoice)
                .FirstOrDefaultAsync(s => s.Id == targetShipmentId);
        }

        return View(new DriverTripsPortalViewModel
        {
            ActiveFilter = normalizedFilter,
            Bookings = bookings,
            SelectedShipment = selectedShipment
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Accept(int shipmentId, int vehicleId, string? rowVersionBase64)
    {
        TempData["ErrorMessage"] = "Chức năng tự nhận chuyến trên sàn đã đóng theo mô hình đội xe công ty. Vui lòng đợi Điều phối viên giao lệnh.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAssignment(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _dispatchService.DriverConfirmAssignmentAsync(id, userId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index), new { selectedId = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddExpense(
        int id,
        ExpenseCategory category,
        decimal amount,
        string? note,
        IFormFile? receiptImage)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.AssignedDriver == null || shipment.AssignedDriver.UserId != userId)
        {
            return Forbid();
        }

        if (amount <= 0)
        {
            TempData["ErrorMessage"] = "Số tiền chi phí phải lớn hơn 0.";
            return RedirectToAction(nameof(Index), new { selectedId = id });
        }

        if (category == ExpenseCategory.Toll && (receiptImage == null || receiptImage.Length == 0))
        {
            TempData["ErrorMessage"] = "Phụ phí cầu đường / BOT bắt buộc phải đính kèm ảnh hóa đơn / biên lai để điều phối viên duyệt hoàn ứng vào ví.";
            return RedirectToAction(nameof(Index), new { selectedId = id });
        }

        string? receiptUrl = null;
        if (receiptImage != null && receiptImage.Length > 0)
        {
            try
            {
                receiptUrl = await _fileStorageService.SavePublicImageAsync(receiptImage, "expenses");
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index), new { selectedId = id });
            }
        }

        var isToll = category == ExpenseCategory.Toll;
        _dbContext.TripExpenses.Add(new TripExpense
        {
            ShipmentId = shipment.Id,
            Category = category,
            Amount = amount,
            Note = note?.Trim(),
            ReceiptImageUrl = receiptUrl,
            RecordedByUserId = userId,
            ApprovalStatus = isToll ? ExpenseApprovalStatus.Pending : ExpenseApprovalStatus.Approved,
            WalletCredited = false,
            ExpenseDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        if (isToll)
        {
            var staffRoleNames = new[] { AppRoles.Dispatcher, AppRoles.Admin };
            var staffIds = await _dbContext.UserRoles
                .Join(_dbContext.Roles.Where(r => r.Name != null && staffRoleNames.Contains(r.Name)),
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, _) => ur.UserId)
                .Join(_dbContext.Users.Where(u => u.IsActive && u.Id != userId),
                    uid => uid,
                    u => u.Id,
                    (uid, _) => uid)
                .Distinct()
                .ToListAsync();

            foreach (var staffId in staffIds)
            {
                await _notificationService.CreateAndSendAsync(
                    staffId,
                    $"Hóa đơn cầu đường mới {shipment.ShipmentCode}",
                    $"Tài xế gửi hóa đơn cầu đường {amount:N0} VNĐ chờ điều phối viên kiểm duyệt hoàn ứng vào ví.",
                    NotificationType.System,
                    nameof(Shipment),
                    shipment.Id,
                    "/Admin/Finance/TollApprovals");
            }

            TempData["SuccessMessage"] = $"Đã gửi hóa đơn cầu đường {amount:N0} VNĐ cho điều phối viên duyệt cộng vào Ví tài xế.";
        }
        else
        {
            TempData["SuccessMessage"] = $"Đã ghi nhận chi phí {amount:N0} VNĐ cho chuyến {shipment.ShipmentCode}.";
        }

        return RedirectToAction(nameof(Index), new { selectedId = id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.VehicleType)
            .Include(s => s.AssignedVehicle!).ThenInclude(v => v.BodyType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .Include(s => s.StatusHistories.OrderByDescending(h => h.ChangedAt))
            .Include(s => s.Bookings.OrderByDescending(b => b.BookedAt))
            .Include(s => s.Expenses.OrderByDescending(e => e.ExpenseDate))
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.AssignedDriverId != driver.Id && !shipment.Bookings.Any(b => b.DriverId == driver.Id))
        {
            return Forbid();
        }

        return View(shipment);
    }

    [HttpGet]
    public async Task<IActionResult> Waybill(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null)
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
            .Include(s => s.Bookings)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.AssignedDriverId != driver.Id && !shipment.Bookings.Any(b => b.DriverId == driver.Id))
        {
            return Forbid();
        }

        ViewBag.BackUrl = Url.Action(nameof(Index), new { selectedId = shipment.Id });
        return View("~/Views/Shared/Waybill.cshtml", shipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ShipmentStatus targetStatus, string? note, IFormFile? proofImage)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _lifecycleService.DriverAdvanceStatusAsync(id, userId, targetStatus, note, proofImage);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportIssue(
        int id,
        ComplaintCategory category,
        string title,
        string description,
        IFormFile? evidenceImage)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _lifecycleService.ReportDisputeAsync(id, userId, category, title, description, evidenceImage);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
