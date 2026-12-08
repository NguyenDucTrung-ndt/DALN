namespace TruckLink.Models.Entities;

/// <summary>
/// Đánh giá sau khi chuyến hàng hoàn thành (1-5 sao, mỗi người tối đa 1 lần/chuyến).
/// </summary>
public class Review
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public string ReviewerUserId { get; set; } = string.Empty;
    public string RevieweeUserId { get; set; } = string.Empty;
    public byte Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
    public ApplicationUser ReviewerUser { get; set; } = null!;
    public ApplicationUser RevieweeUser { get; set; } = null!;
}
