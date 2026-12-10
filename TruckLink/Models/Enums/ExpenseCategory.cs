namespace TruckLink.Models.Enums;

/// <summary>
/// Danh mục chi phí phát sinh trong quá trình thực hiện chuyến hàng.
/// </summary>
public enum ExpenseCategory : byte
{
    Fuel = 0,
    Toll = 1,
    Loading = 2,
    Allowance = 3,
    Maintenance = 4,
    Other = 5
}
