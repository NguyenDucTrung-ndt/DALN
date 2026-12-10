namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái vận hành thực tế của xe tải thuộc đội xe công ty.
/// </summary>
public enum VehicleOperationalStatus : byte
{
    Ready = 0,
    OnTrip = 1,
    Maintenance = 2,
    Inactive = 3
}
