namespace TruckLink.Models.Enums;

/// <summary>
/// Danh mục sự cố khiếu nại vận chuyển.
/// </summary>
public enum ComplaintCategory : byte
{
    CargoDamage = 1,
    LateDelivery = 2,
    Behavior = 3,
    Payment = 4,
    Other = 5
}
