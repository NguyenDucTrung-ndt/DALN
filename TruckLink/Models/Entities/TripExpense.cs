using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Chi phí phát sinh theo chuyến (nhiên liệu, cầu đường, bốc xếp, phụ cấp, sửa chữa dọc đường).
/// </summary>
public class TripExpense
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public string? ReceiptImageUrl { get; set; }
    public string RecordedByUserId { get; set; } = string.Empty;
    public ExpenseApprovalStatus ApprovalStatus { get; set; } = ExpenseApprovalStatus.Approved;
    public bool WalletCredited { get; set; }
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
    public ApplicationUser RecordedByUser { get; set; } = null!;
    public ApplicationUser? ApprovedByUser { get; set; }
}
