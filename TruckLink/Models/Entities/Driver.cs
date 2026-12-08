using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Hồ sơ tài xế gắn 1-1 với tài khoản ApplicationUser.
/// </summary>
public class Driver
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? IdentityNumber { get; set; }
    public string? LicenseNumber { get; set; }
    public string? LicenseClass { get; set; }
    public DateOnly? LicenseExpiryDate { get; set; }
    public int? YearsOfExperience { get; set; }
    public AccountVerificationStatus VerificationStatus { get; set; } = AccountVerificationStatus.Pending;
    public string? RejectionReason { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedByUserId { get; set; }
    public decimal AverageRating { get; set; }
    public int CompletedTripsCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? VerifiedByUser { get; set; }
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<DriverDocument> Documents { get; set; } = new List<DriverDocument>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Shipment> AssignedShipments { get; set; } = new List<Shipment>();
}
