using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Shipper.ViewModels;

public class ShipperShipmentFilterViewModel
{
    public ShipmentStatus? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
    public IReadOnlyList<Shipment> Items { get; set; } = Array.Empty<Shipment>();
}
