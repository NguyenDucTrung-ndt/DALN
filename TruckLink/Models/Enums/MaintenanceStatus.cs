namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái phiếu bảo trì / sửa chữa / đăng kiểm phương tiện.
/// </summary>
public enum MaintenanceStatus : byte
{
    Scheduled = 0,
    InProgress = 1,
    Completed = 2
}
