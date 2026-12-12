using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.ViewComponents;

public class AdminSidebarViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _dbContext;

    public AdminSidebarViewComponent(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(string currentController, string? currentAction = null, bool isMobile = false)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var limit = today.AddDays(30);

        var pendingDrivers = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.VerificationStatus == AccountVerificationStatus.Pending);

        var pendingVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending);

        var openShipments = await _dbContext.Shipments.AsNoTracking()
            .CountAsync(s => s.Status == ShipmentStatus.Open);

        var openComplaints = await _dbContext.Complaints.AsNoTracking()
            .CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating);

        var expiringVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.InspectionExpiryDate.HasValue && v.InspectionExpiryDate.Value <= limit);

        var expiringDrivers = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.User.IsActive && d.LicenseExpiryDate.HasValue && d.LicenseExpiryDate.Value <= limit);

        var activeMaint = await _dbContext.VehicleMaintenances.AsNoTracking()
            .CountAsync(m => m.Status != MaintenanceStatus.Completed);

        var unpaidInvoices = await _dbContext.Invoices.AsNoTracking()
            .CountAsync(i => i.Status != PaymentStatus.Paid);

        var pendingTolls = await _dbContext.TripExpenses.AsNoTracking()
            .CountAsync(e => e.Category == ExpenseCategory.Toll && e.ApprovalStatus == ExpenseApprovalStatus.Pending);

        var pendingSlaReviews = await _dbContext.Shipments.AsNoTracking()
            .CountAsync(s => s.SlaStatus == DeliverySlaStatus.LateUnderReview);

        var vm = new AdminSidebarBadgesViewModel
        {
            CurrentController = currentController,
            CurrentAction = currentAction ?? string.Empty,
            IsMobile = isMobile,
            IsAdminOnly = HttpContext.User.IsInRole(AppRoles.Admin),
            PendingDriversCount = pendingDrivers,
            PendingVehiclesCount = pendingVehicles,
            OpenShipmentsCount = openShipments,
            OpenComplaintsCount = openComplaints,
            ExpiringAlertsCount = expiringVehicles + expiringDrivers + activeMaint,
            UnpaidInvoicesCount = unpaidInvoices,
            PendingTollApprovalsCount = pendingTolls,
            PendingSlaReviewsCount = pendingSlaReviews
        };

        return View(vm);
    }
}
