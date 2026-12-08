using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Hồ sơ chủ hàng cá nhân hoặc doanh nghiệp gắn 1-1 với ApplicationUser.
/// </summary>
public class Shipper
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public ShipperType ShipperType { get; set; } = ShipperType.Individual;
    public string? TaxCode { get; set; }
    public string BusinessAddress { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public AccountVerificationStatus VerificationStatus { get; set; } = AccountVerificationStatus.Pending;
    public string? RejectionReason { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedByUserId { get; set; }
    public decimal AverageRating { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? VerifiedByUser { get; set; }
    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
}
