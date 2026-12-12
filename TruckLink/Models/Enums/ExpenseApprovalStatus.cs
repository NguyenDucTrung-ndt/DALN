namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái kiểm duyệt hóa đơn / chứng từ chi phí chuyến (đặc biệt phụ phí cầu đường BOT).
/// </summary>
public enum ExpenseApprovalStatus : byte
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
