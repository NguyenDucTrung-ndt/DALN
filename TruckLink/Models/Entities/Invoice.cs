using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Hóa đơn công nợ khách hàng cho từng chuyến hàng.
/// </summary>
public class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int ShipmentId { get; set; }
    public int ShipperId { get; set; }
    public decimal BaseFreightAmount { get; set; }
    public decimal EarlyDiscountAmount { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Unpaid;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? Note { get; set; }

    public Shipment Shipment { get; set; } = null!;
    public Shipper Shipper { get; set; } = null!;
}
