namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái đặt chuyến (Booking).
/// </summary>
public enum BookingStatus : byte
{
    Active = 1,
    Completed = 2,
    Cancelled = 3
}
