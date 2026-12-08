using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Shipper.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var shipper = await _dbContext.Shippers
            .AsNoTracking()
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (shipper == null)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var statusCounts = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.ShipperId == shipper.Id)
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountFor(params ShipmentStatus[] statuses) =>
            statusCounts.Where(x => statuses.Contains(x.Status)).Sum(x => x.Count);

        var recentShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Requirement!)
                .ThenInclude(r => r.RequiredVehicleType)
            .Where(s => s.ShipperId == shipper.Id)
            .OrderByDescending(s => s.CreatedAt)
            .Take(6)
            .ToListAsync();

        var vm = new ShipperDashboardViewModel
        {
            DisplayName = !string.IsNullOrWhiteSpace(shipper.CompanyName) ? shipper.CompanyName : shipper.User.FullName,
            VerificationStatus = shipper.VerificationStatus,
            TotalShipments = statusCounts.Sum(x => x.Count),
            OpenShipments = CountFor(ShipmentStatus.Open),
            AssignedShipments = CountFor(ShipmentStatus.Assigned),
            InTransitShipments = CountFor(ShipmentStatus.GoingToPickup, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.Delivered),
            CompletedShipments = CountFor(ShipmentStatus.Completed),
            CancelledShipments = CountFor(ShipmentStatus.Cancelled),
            DisputedShipments = CountFor(ShipmentStatus.Disputed),
            RecentShipments = recentShipments
        };

        return View(vm);
    }
}
