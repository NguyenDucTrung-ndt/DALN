namespace TruckLink.Models.Enums;

/// <summary>
/// Vòng đời 9 trạng thái của chuyến hàng trên TruckLink.
/// </summary>
public enum ShipmentStatus : byte
{
    Open = 0,
    Assigned = 1,
    GoingToPickup = 2,
    PickedUp = 3,
    InTransit = 4,
    Delivered = 5,
    Completed = 6,
    Cancelled = 7,
    Disputed = 8
}
