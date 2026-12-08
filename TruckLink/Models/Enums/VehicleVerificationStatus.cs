namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái kiểm duyệt phương tiện.
/// </summary>
public enum VehicleVerificationStatus : byte
{
    Pending = 0,
    Verified = 1,
    Rejected = 2,
    Locked = 3
}
