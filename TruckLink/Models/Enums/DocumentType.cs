namespace TruckLink.Models.Enums;

/// <summary>
/// Loại tài liệu pháp lý do tài xế tải lên để kiểm duyệt.
/// </summary>
public enum DocumentType : byte
{
    IdCard = 1,
    DriverLicense = 2,
    VehicleRegistration = 3,
    VehicleInspection = 4,
    Other = 5
}
