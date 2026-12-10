namespace TruckLink.Models.Entities;

/// <summary>
/// Bảng giá cước vận tải chuẩn của công ty theo loại xe, tải trọng và cự ly km.
/// </summary>
public class PricingRule
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int VehicleTypeId { get; set; }
    public int? BodyTypeId { get; set; }
    public decimal MinPayloadTons { get; set; }
    public decimal MaxPayloadTons { get; set; }
    public decimal BaseFare { get; set; }
    public decimal PricePerKm { get; set; }
    public decimal ColdChainSurchargePercent { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public VehicleType VehicleType { get; set; } = null!;
    public VehicleBodyType? BodyType { get; set; }
}
