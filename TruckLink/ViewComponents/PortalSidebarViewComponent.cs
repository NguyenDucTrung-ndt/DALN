using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;
using TruckLink.ViewModels;

namespace TruckLink.ViewComponents;

public class PortalSidebarViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _dbContext;

    public PortalSidebarViewComponent(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(
        string role,
        string currentController,
        string? activeFilter = null,
        bool isMobile = false)
    {
        var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var vm = new PortalSidebarViewModel
        {
            Role = role,
            CurrentController = currentController,
            ActiveFilter = activeFilter,
            IsMobile = isMobile
        };

        if (string.IsNullOrWhiteSpace(userId))
        {
            return View(vm);
        }

        if (string.Equals(role, AppRoles.Driver, StringComparison.OrdinalIgnoreCase))
        {
            var driver = await _dbContext.Drivers
                .AsNoTracking()
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserId == userId);

            vm.OpenMarketplaceCount = await _dbContext.Shipments.AsNoTracking()
                .CountAsync(s => s.Status == ShipmentStatus.Open);

            if (driver != null)
            {
                vm.DisplayName = driver.User.FullName;
                vm.VerificationStatus = driver.VerificationStatus;

                var bookingStatuses = await _dbContext.Bookings
                    .AsNoTracking()
                    .Where(b => b.DriverId == driver.Id)
                    .Select(b => b.Shipment.Status)
                    .ToListAsync();

                vm.DriverTotalTrips = bookingStatuses.Count;
                vm.DriverPickupTrips = bookingStatuses.Count(st => st is ShipmentStatus.Assigned or ShipmentStatus.GoingToPickup);
                vm.DriverInTransitTrips = bookingStatuses.Count(st => st is ShipmentStatus.PickedUp or ShipmentStatus.InTransit or ShipmentStatus.Delivered);
                vm.DriverCompletedTrips = bookingStatuses.Count(st => st == ShipmentStatus.Completed);

                var vehicles = await _dbContext.Vehicles
                    .AsNoTracking()
                    .Where(v => v.DriverId == driver.Id && !v.IsDeleted)
                    .Select(v => v.VerificationStatus)
                    .ToListAsync();

                vm.TotalVehiclesCount = vehicles.Count;
                vm.VerifiedVehiclesCount = vehicles.Count(v => v == VehicleVerificationStatus.Verified);
                vm.DriverWalletBalance = driver.WalletBalance;
                vm.DriverPendingTollCount = await _dbContext.TripExpenses
                    .AsNoTracking()
                    .CountAsync(e => e.Category == ExpenseCategory.Toll &&
                                     e.ApprovalStatus == ExpenseApprovalStatus.Pending &&
                                     (e.RecordedByUserId == userId || e.Shipment.AssignedDriverId == driver.Id));
            }
        }
        else if (string.Equals(role, AppRoles.Shipper, StringComparison.OrdinalIgnoreCase))
        {
            var shipper = await _dbContext.Shippers
                .AsNoTracking()
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (shipper != null)
            {
                vm.DisplayName = !string.IsNullOrWhiteSpace(shipper.CompanyName)
                    ? shipper.CompanyName
                    : shipper.User.FullName;
                vm.VerificationStatus = shipper.VerificationStatus;

                var shipmentStatuses = await _dbContext.Shipments
                    .AsNoTracking()
                    .Where(s => s.ShipperId == shipper.Id)
                    .Select(s => s.Status)
                    .ToListAsync();

                vm.ShipperTotalShipments = shipmentStatuses.Count;
                vm.ShipperOpenCount = shipmentStatuses.Count(st => st == ShipmentStatus.Open);
                vm.ShipperActiveCount = shipmentStatuses.Count(st => st is ShipmentStatus.Assigned or ShipmentStatus.GoingToPickup or ShipmentStatus.PickedUp or ShipmentStatus.InTransit or ShipmentStatus.Delivered);
                vm.ShipperCompletedCount = shipmentStatuses.Count(st => st == ShipmentStatus.Completed);
                vm.ShipperCancelledCount = shipmentStatuses.Count(st => st == ShipmentStatus.Cancelled);

                vm.ShipperOpenComplaintsCount = await _dbContext.Complaints
                    .AsNoTracking()
                    .CountAsync(c => c.ReporterUserId == userId && (c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating));

                vm.ShipperUnpaidInvoicesCount = await _dbContext.Invoices
                    .AsNoTracking()
                    .CountAsync(i => i.ShipperId == shipper.Id && i.Status != PaymentStatus.Paid);
            }
        }

        return View(vm);
    }
}
