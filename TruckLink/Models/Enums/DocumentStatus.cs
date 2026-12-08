namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái kiểm duyệt từng tài liệu đính kèm.
/// </summary>
public enum DocumentStatus : byte
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
