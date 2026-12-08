using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Nhật ký thay đổi trạng thái chuyến hàng phục vụ theo dõi và đối soát.
/// </summary>
public class ShipmentStatusHistory
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public string ChangedByUserId { get; set; } = string.Empty;
    public ShipmentStatus? OldStatus { get; set; }
    public ShipmentStatus NewStatus { get; set; }
    public string? Note { get; set; }
    public string? ProofImageUrl { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
    public ApplicationUser ChangedByUser { get; set; } = null!;
}
