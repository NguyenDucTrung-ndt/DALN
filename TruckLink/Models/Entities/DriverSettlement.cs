using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Bảng quyết toán lương và phụ cấp chuyến hàng tháng của tài xế nhân viên.
/// </summary>
public class DriverSettlement
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int CompletedTrips { get; set; }
    public decimal TotalDistanceKm { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal TripAllowanceTotal { get; set; }
    public decimal Bonus { get; set; }
    public decimal Deduction { get; set; }
    public decimal TotalPayable { get; set; }
    public SettlementStatus Status { get; set; } = SettlementStatus.Draft;
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Driver Driver { get; set; } = null!;
}
