namespace TruckLink.Models.Entities;

/// <summary>
/// Danh mục loại phương tiện (xe tải, xe đầu kéo, xe container, xe ben...).
/// </summary>
public class VehicleType
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool SupportsContainer { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<ShipmentRequirement> ShipmentRequirements { get; set; } = new List<ShipmentRequirement>();
}
