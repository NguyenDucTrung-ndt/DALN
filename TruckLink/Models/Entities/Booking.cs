using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Lịch sử đặt chuyến FCFS; mỗi chuyến tối đa một bản ghi Active/Completed.
/// </summary>
public class Booking
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public int DriverId { get; set; }
    public int VehicleId { get; set; }
    public decimal AcceptedPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Active;
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public Shipment Shipment { get; set; } = null!;
    public Driver Driver { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
}
