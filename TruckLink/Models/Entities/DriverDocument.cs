using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Giấy tờ xác minh của tài xế hoặc phương tiện (CCCD, GPLX, đăng ký xe, đăng kiểm).
/// </summary>
public class DriverDocument
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int? VehicleId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? ReviewNote { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByUserId { get; set; }

    public Driver Driver { get; set; } = null!;
    public Vehicle? Vehicle { get; set; }
    public ApplicationUser? ReviewedByUser { get; set; }
}
