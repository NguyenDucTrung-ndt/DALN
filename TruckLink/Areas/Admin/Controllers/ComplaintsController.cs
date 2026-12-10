using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class ComplaintsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public ComplaintsController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<IActionResult> Index(ComplaintStatus? status, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);

        var query = _dbContext.Complaints
            .AsNoTracking()
            .Include(c => c.Shipment)
            .Include(c => c.ReporterUser)
            .Include(c => c.AgainstUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Status = status;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var complaint = await _dbContext.Complaints
            .AsNoTracking()
            .Include(c => c.Shipment).ThenInclude(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(c => c.Shipment).ThenInclude(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(c => c.ReporterUser)
            .Include(c => c.AgainstUser)
            .Include(c => c.ResolvedByAdmin)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (complaint == null)
        {
            return NotFound();
        }

        return View(complaint);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(
        int id,
        ComplaintStatus newStatus,
        ShipmentStatus? finalShipmentStatus,
        string resolutionNote)
    {
        if (string.IsNullOrWhiteSpace(resolutionNote))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập ghi chú kết quả xử lý khiếu nại.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var complaint = await _dbContext.Complaints
            .Include(c => c.Shipment).ThenInclude(s => s.Bookings)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (complaint == null)
        {
            return NotFound();
        }

        var oldComplaintStatus = complaint.Status.ToString();
        var now = DateTime.UtcNow;
        var trimmedNote = resolutionNote.Trim();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        complaint.Status = newStatus;
        complaint.ResolutionNote = trimmedNote;
        if (newStatus == ComplaintStatus.Resolved || newStatus == ComplaintStatus.Rejected)
        {
            complaint.ResolvedByAdminId = adminUserId;
            complaint.ResolvedAt = now;
        }

        if (complaint.Shipment.Status == ShipmentStatus.Disputed &&
            finalShipmentStatus.HasValue &&
            (finalShipmentStatus.Value == ShipmentStatus.Completed || finalShipmentStatus.Value == ShipmentStatus.Cancelled))
        {
            var oldShipStatus = complaint.Shipment.Status;
            complaint.Shipment.Status = finalShipmentStatus.Value;
            complaint.Shipment.UpdatedAt = now;

            if (finalShipmentStatus.Value == ShipmentStatus.Completed)
            {
                complaint.Shipment.CompletedAt = now;
                foreach (var b in complaint.Shipment.Bookings.Where(x => x.Status == BookingStatus.Active))
                {
                    b.Status = BookingStatus.Completed;
                    b.CompletedAt = now;
                }
            }
            else
            {
                complaint.Shipment.CancelledAt = now;
                complaint.Shipment.CancelledByUserId = adminUserId;
                complaint.Shipment.CancellationReason = $"Đóng tranh chấp: {trimmedNote}";
                foreach (var b in complaint.Shipment.Bookings.Where(x => x.Status == BookingStatus.Active))
                {
                    b.Status = BookingStatus.Cancelled;
                    b.CancelledAt = now;
                    b.CancellationReason = trimmedNote;
                }
            }

            _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
            {
                ShipmentId = complaint.ShipmentId,
                ChangedByUserId = adminUserId,
                OldStatus = oldShipStatus,
                NewStatus = finalShipmentStatus.Value,
                Note = $"Admin xử lý khiếu nại #{complaint.Id}: {trimmedNote}",
                ChangedAt = now
            });
        }

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        await _auditLogService.LogAsync(
            adminUserId, "ResolveComplaint", "Complaint", id.ToString(),
            oldComplaintStatus, newStatus.ToString(),
            trimmedNote, HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            complaint.ReporterUserId,
            $"Khiếu nại #{complaint.Id} đã được cập nhật",
            $"Kết quả xử lý: {trimmedNote}",
            NotificationType.ComplaintUpdate, nameof(Complaint), complaint.Id, null);

        if (!string.IsNullOrWhiteSpace(complaint.AgainstUserId))
        {
            await _notificationService.CreateAndSendAsync(
                complaint.AgainstUserId,
                $"Cập nhật xử lý khiếu nại chuyến {complaint.Shipment.ShipmentCode}",
                $"Kết quả xử lý từ Quản trị viên: {trimmedNote}",
                NotificationType.ComplaintUpdate, nameof(Complaint), complaint.Id, null);
        }

        TempData["SuccessMessage"] = $"Đã cập nhật kết quả xử lý khiếu nại #{complaint.Id}.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
