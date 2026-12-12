namespace TruckLink.Models.Enums;

/// <summary>
/// Nhóm lý do bất khả kháng để miễn trừ phạt giao quá hạn cho tài xế.
/// </summary>
public enum PenaltyWaiveReasonCategory : byte
{
    VehicleBreakdown = 0,
    TrafficJam = 1,
    WeatherDisaster = 2,
    CustomerWarehouseDelay = 3,
    PoliceOrInspection = 4,
    Other = 5
}
