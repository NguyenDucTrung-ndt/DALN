namespace TruckLink.Models.Entities;

/// <summary>
/// Nhật ký kiểm toán các thao tác nhạy cảm của Admin.
/// </summary>
public class AdminAuditLog
{
    public int Id { get; set; }
    public string AdminUserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public string TargetEntityId { get; set; } = string.Empty;
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser AdminUser { get; set; } = null!;
}
