using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Chuyến hàng do Chủ hàng đăng, hỗ trợ vòng đời 9 trạng thái và RowVersion chống nhận trùng FCFS.
/// </summary>
public class Shipment
{
    public int Id { get; set; }
    public string ShipmentCode { get; set; } = string.Empty;
    public int ShipperId { get; set; }
    public int? AssignedDriverId { get; set; }
    public int? AssignedVehicleId { get; set; }

    // Nhóm thông tin hàng hóa
    public string CargoName { get; set; } = string.Empty;
    public string CargoType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? Quantity { get; set; }
    public string? QuantityUnit { get; set; }
    public decimal WeightTons { get; set; }
    public string? CargoDimensions { get; set; }
    public decimal? VolumeM3 { get; set; }
    public string? CargoImageUrl { get; set; }

    // Nhóm thông tin vận chuyển
    public string PickupProvince { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public decimal? PickupLatitude { get; set; }
    public decimal? PickupLongitude { get; set; }
    public string DeliveryProvince { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public decimal? DeliveryLatitude { get; set; }
    public decimal? DeliveryLongitude { get; set; }
    public decimal? EstimatedDistanceKm { get; set; }
    public int? EstimatedDurationMinutes { get; set; }
    public DateTime PickupTime { get; set; }
    public DateTime ExpectedDeliveryTime { get; set; }
    public decimal OfferedPrice { get; set; }
    public decimal? QuotedPrice { get; set; }
    public decimal? FinalPrice { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public string? Notes { get; set; }

    // Nhóm trạng thái & kiểm soát đồng thời
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Open;
    public string? CancellationReason { get; set; }
    public string? CancelledByUserId { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DeliverySlaStatus SlaStatus { get; set; } = DeliverySlaStatus.None;
    public int SlaDiffMinutes { get; set; }
    public int EarlyHours { get; set; }
    public decimal EarlyBonusPercent { get; set; }
    public decimal EarlyDeliveryBonus { get; set; }
    public decimal EarlyInvoiceDiscount { get; set; }
    public int LateHours { get; set; }
    public decimal LateDeliveryPenalty { get; set; }
    public bool PenaltyWaived { get; set; }
    public PenaltyWaiveReasonCategory? PenaltyWaiveCategory { get; set; }
    public string? PenaltyWaiveReason { get; set; }
    public string? PenaltyReviewedByUserId { get; set; }
    public DateTime? PenaltyReviewedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Shipper Shipper { get; set; } = null!;
    public Driver? AssignedDriver { get; set; }
    public Vehicle? AssignedVehicle { get; set; }
    public ApplicationUser? CancelledByUser { get; set; }
    public ApplicationUser? PenaltyReviewedByUser { get; set; }
    public ShipmentRequirement? Requirement { get; set; }
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<ShipmentStatusHistory> StatusHistories { get; set; } = new List<ShipmentStatusHistory>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    public ICollection<TripExpense> Expenses { get; set; } = new List<TripExpense>();
    public Invoice? Invoice { get; set; }
}
