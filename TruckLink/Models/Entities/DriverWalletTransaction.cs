using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Sổ cái ghi nhận mọi biến động cộng hoàn ứng cầu đường hoặc tất toán chi trả trên Ví tài xế.
/// </summary>
public class DriverWalletTransaction
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int? ShipmentId { get; set; }
    public int? TripExpenseId { get; set; }
    public WalletTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Description { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Driver Driver { get; set; } = null!;
    public Shipment? Shipment { get; set; }
    public TripExpense? TripExpense { get; set; }
    public ApplicationUser CreatedByUser { get; set; } = null!;
}
