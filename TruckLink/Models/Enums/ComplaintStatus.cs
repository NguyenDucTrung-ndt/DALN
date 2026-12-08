namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái xử lý khiếu nại.
/// </summary>
public enum ComplaintStatus : byte
{
    Open = 0,
    Investigating = 1,
    Resolved = 2,
    Rejected = 3
}
