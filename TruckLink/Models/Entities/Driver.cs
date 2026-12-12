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
    public string? EmployeeCode { get; set; }
    public DriverAvailabilityStatus AvailabilityStatus { get; set; } = DriverAvailabilityStatus.Available;
    public string? BaseDepot { get; set; }
    public DateOnly? HireDate { get; set; }
    public decimal BaseSalary { get; set; } = 9_000_000m;
    public decimal TripAllowanceRate { get; set; } = 350_000m;
    public decimal WalletBalance { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? VerifiedByUser { get; set; }
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<DriverDocument> Documents { get; set; } = new List<DriverDocument>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Shipment> AssignedShipments { get; set; } = new List<Shipment>();
    public ICollection<DriverSettlement> Settlements { get; set; } = new List<DriverSettlement>();
    public ICollection<DriverWalletTransaction> WalletTransactions { get; set; } = new List<DriverWalletTransaction>();
}
