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
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
    public ApplicationUser RecordedByUser { get; set; } = null!;
}
