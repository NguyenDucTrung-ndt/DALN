using TruckLink.Models.Enums;

namespace TruckLink.ViewModels;

public class PortalSidebarViewModel
{
    public string Role { get; set; } = string.Empty;
    public string CurrentController { get; set; } = string.Empty;
    public string? ActiveFilter { get; set; }
    public bool IsMobile { get; set; }

    public string DisplayName { get; set; } = string.Empty;
    public AccountVerificationStatus VerificationStatus { get; set; } = AccountVerificationStatus.Pending;

    // Driver counts
    public int DriverTotalTrips { get; set; }
    public int DriverPickupTrips { get; set; }
    public int DriverInTransitTrips { get; set; }
    public int DriverCompletedTrips { get; set; }
    public int OpenMarketplaceCount { get; set; }
    public int VerifiedVehiclesCount { get; set; }
    public int TotalVehiclesCount { get; set; }
    public decimal DriverWalletBalance { get; set; }
    public int DriverPendingTollCount { get; set; }

    // Shipper counts
    public int ShipperTotalShipments { get; set; }
    public int ShipperOpenCount { get; set; }
    public int ShipperActiveCount { get; set; }
    public int ShipperCompletedCount { get; set; }
    public int ShipperCancelledCount { get; set; }
    public int ShipperOpenComplaintsCount { get; set; }
    public int ShipperUnpaidInvoicesCount { get; set; }
}
