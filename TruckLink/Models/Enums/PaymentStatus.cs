namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái thanh toán của chuyến hàng và hóa đơn khách hàng.
/// </summary>
public enum PaymentStatus : byte
{
    Unpaid = 0,
    PartiallyPaid = 1,
    Paid = 2
}
