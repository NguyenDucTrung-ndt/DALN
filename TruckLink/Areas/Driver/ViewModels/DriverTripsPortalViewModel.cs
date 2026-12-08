using TruckLink.Models.Entities;

namespace TruckLink.Areas.Driver.ViewModels;

public class DriverTripsPortalViewModel
{
    public string? ActiveFilter { get; set; }
    public IReadOnlyList<Booking> Bookings { get; set; } = Array.Empty<Booking>();
    public Shipment? SelectedShipment { get; set; }
}
