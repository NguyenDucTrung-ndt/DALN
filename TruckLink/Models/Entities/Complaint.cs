using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Khiếu nại sự cố vận chuyển do Chủ hàng hoặc Tài xế gửi để Admin xử lý.
/// </summary>
public class Complaint
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public string ReporterUserId { get; set; } = string.Empty;
    public string? AgainstUserId { get; set; }
    public ComplaintCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? EvidenceImageUrl { get; set; }
    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;
    public string? ResolutionNote { get; set; }
    public string? ResolvedByAdminId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public Shipment Shipment { get; set; } = null!;
    public ApplicationUser ReporterUser { get; set; } = null!;
    public ApplicationUser? AgainstUser { get; set; }
    public ApplicationUser? ResolvedByAdmin { get; set; }
}
