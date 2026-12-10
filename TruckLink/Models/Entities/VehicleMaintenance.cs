using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Phiếu bảo dưỡng, sửa chữa hoặc gia hạn đăng kiểm cho xe tải công ty.
/// </summary>
public class VehicleMaintenance
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public string MaintenanceType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedDate { get; set; }
    public DateOnly? NextServiceDate { get; set; }
    public int? OdometerKm { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;
    public string? ReportedByUserId { get; set; }
    public string? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Vehicle Vehicle { get; set; } = null!;
    public ApplicationUser? ReportedByUser { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }
}
