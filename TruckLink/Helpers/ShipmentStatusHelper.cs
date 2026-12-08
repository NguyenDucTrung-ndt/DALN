using TruckLink.Models.Enums;

namespace TruckLink.Helpers;

public static class ShipmentStatusHelper
{
    public static (string BadgeClass, string Label) GetBadge(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Open => ("bg-primary", "Đang tìm tài xế"),
        ShipmentStatus.Assigned => ("bg-info text-dark", "Đã có tài xế"),
        ShipmentStatus.GoingToPickup => ("bg-warning text-dark", "Đang đến lấy hàng"),
        ShipmentStatus.PickedUp => ("bg-warning text-dark", "Đã lấy hàng"),
        ShipmentStatus.InTransit => ("bg-primary", "Đang vận chuyển"),
        ShipmentStatus.Delivered => ("bg-success", "Đã giao hàng"),
        ShipmentStatus.Completed => ("bg-success", "Hoàn thành"),
        ShipmentStatus.Cancelled => ("bg-secondary", "Đã hủy"),
        ShipmentStatus.Disputed => ("bg-danger", "Đang khiếu nại"),
        _ => ("bg-light text-dark", status.ToString())
    };
}
