namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái sẵn sàng nhận lệnh điều xe của tài xế nhân viên công ty.
/// </summary>
public enum DriverAvailabilityStatus : byte
{
    Available = 0,
    OnTrip = 1,
    OnLeave = 2
}
