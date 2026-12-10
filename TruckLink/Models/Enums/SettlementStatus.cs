namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái bảng lương & quyết toán chuyến hàng tháng của tài xế.
/// </summary>
public enum SettlementStatus : byte
{
    Draft = 0,
    Confirmed = 1,
    Paid = 2
}
