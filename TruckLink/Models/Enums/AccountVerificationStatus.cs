namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái xác minh hồ sơ Tài xế / Chủ hàng.
/// </summary>
public enum AccountVerificationStatus : byte
{
    Pending = 0,
    Verified = 1,
    Rejected = 2,
    Suspended = 3
}
