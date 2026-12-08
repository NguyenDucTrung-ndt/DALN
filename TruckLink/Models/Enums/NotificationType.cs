namespace TruckLink.Models.Enums;

/// <summary>
/// Phân loại thông báo gửi đến người dùng.
/// </summary>
public enum NotificationType : byte
{
    NewShipment = 1,
    BookingAccepted = 2,
    StatusUpdated = 3,
    VerificationResult = 4,
    ComplaintUpdate = 5,
    System = 6
}
