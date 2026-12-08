namespace TruckLink.Constants;

/// <summary>
/// Danh mục loại hàng hóa tiêu chuẩn trên nền tảng TruckLink.
/// </summary>
public static class CargoTypes
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "Hàng tiêu dùng & FMCG",
        "Nông sản & Thực phẩm khô",
        "Hàng đông lạnh & Thủy hải sản",
        "Vật liệu xây dựng & Sắt thép",
        "Máy móc & Thiết bị công nghiệp",
        "Hàng điện tử & Gia dụng",
        "Dệt may & Da giày",
        "Hóa chất & Phân bón đóng bao",
        "Nội thất & Đồ gỗ",
        "Hàng nguyên container (FCL)",
        "Hàng hóa khác"
    };
}
