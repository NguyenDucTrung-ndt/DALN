using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Shipper.ViewModels;

public class ShipperDashboardViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public AccountVerificationStatus VerificationStatus { get; set; }
    public int TotalShipments { get; set; }
    public int OpenShipments { get; set; }
    public int AssignedShipments { get; set; }
    public int InTransitShipments { get; set; }
    public int CompletedShipments { get; set; }
    public int CancelledShipments { get; set; }
    public int DisputedShipments { get; set; }

    public IReadOnlyList<Shipment> RecentShipments { get; set; } = Array.Empty<Shipment>();
}
