namespace TruckLink.Models.Entities;

/// <summary>
/// Danh mục mức tải trọng tham khảo (1 tấn, 2 tấn, 5 tấn, 8 tấn, 10 tấn...).
/// </summary>
public class LoadCapacity
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal WeightTons { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}
