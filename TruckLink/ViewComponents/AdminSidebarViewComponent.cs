using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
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

    public async Task<IViewComponentResult> InvokeAsync(string currentController, bool isMobile = false)
    {
        var pendingDrivers = await _dbContext.Drivers.AsNoTracking()
            .CountAsync(d => d.VerificationStatus == AccountVerificationStatus.Pending);

        var pendingVehicles = await _dbContext.Vehicles.AsNoTracking()
            .CountAsync(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Pending);

        var openShipments = await _dbContext.Shipments.AsNoTracking()
            .CountAsync(s => s.Status == ShipmentStatus.Open);

        var openComplaints = await _dbContext.Complaints.AsNoTracking()
            .CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.Investigating);

        var vm = new AdminSidebarBadgesViewModel
        {
            CurrentController = currentController,
            IsMobile = isMobile,
            PendingDriversCount = pendingDrivers,
            PendingVehiclesCount = pendingVehicles,
            OpenShipmentsCount = openShipments,
            OpenComplaintsCount = openComplaints
        };

        return View(vm);
    }
}
