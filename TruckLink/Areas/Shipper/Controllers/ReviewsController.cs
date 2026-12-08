using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public ReviewsController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int shipmentId, byte rating, string? comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var shipment = await _dbContext.Shipments
            .Include(s => s.Shipper)
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == shipmentId);

        if (shipment == null)
        {
            return NotFound();
        }

        if (shipment.Shipper.UserId != userId)
        {
            return Forbid();
        }

        if (shipment.Status != ShipmentStatus.Completed || shipment.AssignedDriver == null)
        {
            TempData["ErrorMessage"] = "Chỉ có thể đánh giá sau khi chuyến hàng đã hoàn thành.";
            return RedirectToAction("Details", "Shipments", new { area = AppRoles.Shipper, id = shipmentId });
        }

        if (rating < 1 || rating > 5)
        {
            TempData["ErrorMessage"] = "Số sao đánh giá phải từ 1 đến 5.";
            return RedirectToAction("Details", "Shipments", new { area = AppRoles.Shipper, id = shipmentId });
        }

        var alreadyReviewed = await _dbContext.Reviews
            .AnyAsync(r => r.ShipmentId == shipmentId && r.ReviewerUserId == userId);

        if (alreadyReviewed)
        {
            TempData["ErrorMessage"] = "Bạn đã đánh giá chuyến hàng này rồi.";
            return RedirectToAction("Details", "Shipments", new { area = AppRoles.Shipper, id = shipmentId });
        }

        var driverUserId = shipment.AssignedDriver.UserId;
        _dbContext.Reviews.Add(new Review
        {
            ShipmentId = shipmentId,
            ReviewerUserId = userId!,
            RevieweeUserId = driverUserId,
            Rating = rating,
            Comment = comment?.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();

        var avg = await _dbContext.Reviews
            .Where(r => r.RevieweeUserId == driverUserId)
            .AverageAsync(r => (double)r.Rating);

        shipment.AssignedDriver.AverageRating = Math.Round((decimal)avg, 2);
        shipment.AssignedDriver.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cảm ơn bạn đã gửi đánh giá cho tài xế.";
        return RedirectToAction("Details", "Shipments", new { area = AppRoles.Shipper, id = shipmentId });
    }
}
