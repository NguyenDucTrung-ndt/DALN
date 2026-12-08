namespace TruckLink.Models.Entities;

/// <summary>
/// Danh mục kiểu thùng xe độc lập (mui bạt, thùng kín, cánh dơi, đông lạnh, xe sàn...).
/// </summary>
public class VehicleBodyType
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<ShipmentRequirement> ShipmentRequirements { get; set; } = new List<ShipmentRequirement>();
}
