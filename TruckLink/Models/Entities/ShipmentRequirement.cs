namespace TruckLink.Models.Entities;

/// <summary>
/// Yêu cầu phương tiện 1-1 gắn với chuyến hàng (loại xe, tải trọng tối thiểu, kiểu thùng, container).
/// </summary>
public class ShipmentRequirement
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public int RequiredVehicleTypeId { get; set; }
    public int? RequiredBodyTypeId { get; set; }
    public decimal MinPayloadTons { get; set; }
    public int? RequiredContainerSizeFeet { get; set; }
    public decimal? MinLengthMeters { get; set; }
    public decimal? MinWidthMeters { get; set; }
    public decimal? MinHeightMeters { get; set; }
    public decimal? MinVolumeM3 { get; set; }
    public string? SpecialRequirements { get; set; }

    public Shipment Shipment { get; set; } = null!;
    public VehicleType RequiredVehicleType { get; set; } = null!;
    public VehicleBodyType? RequiredBodyType { get; set; }
}
