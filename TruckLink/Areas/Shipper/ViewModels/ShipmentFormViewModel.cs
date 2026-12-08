using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TruckLink.Constants;

namespace TruckLink.Areas.Shipper.ViewModels;

public class ShipmentFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    // 1. Thông tin hàng hóa
    [Required(ErrorMessage = "Vui lòng nhập tên hàng hóa.")]
    [StringLength(200)]
    [Display(Name = "Tên hàng hóa")]
    public string CargoName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại hàng hóa.")]
    [StringLength(100)]
    [Display(Name = "Loại hàng hóa")]
    public string CargoType { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Mô tả chi tiết hàng hóa")]
    public string? Description { get; set; }

    [Range(1, 1000000, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    [Display(Name = "Số lượng")]
    public int? Quantity { get; set; }

    [StringLength(50)]
    [Display(Name = "Đơn vị tính (kiện, pallet, bao...)")]
    public string? QuantityUnit { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập khối lượng hàng (tấn).")]
    [Range(0.1, 200, ErrorMessage = "Khối lượng hàng từ 0.1 đến 200 tấn.")]
    [Display(Name = "Khối lượng hàng (tấn)")]
    public decimal WeightTons { get; set; }

    [StringLength(100)]
    [Display(Name = "Kích thước lô hàng")]
    public string? CargoDimensions { get; set; }

    [Range(0.1, 1000, ErrorMessage = "Thể tích phải lớn hơn 0.")]
    [Display(Name = "Thể tích lô hàng (m³)")]
    public decimal? VolumeM3 { get; set; }

    [Display(Name = "Hình ảnh hàng hóa")]
    public IFormFile? CargoImageFile { get; set; }
    public string? ExistingCargoImageUrl { get; set; }

    // 2. Thông tin vận chuyển
    [Required(ErrorMessage = "Vui lòng chọn Tỉnh/Thành phố lấy hàng.")]
    [Display(Name = "Tỉnh/Thành phố lấy hàng")]
    public string PickupProvince { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ lấy hàng chi tiết.")]
    [StringLength(300)]
    [Display(Name = "Địa chỉ lấy hàng chi tiết")]
    public string PickupAddress { get; set; } = string.Empty;

    [Range(-90, 90, ErrorMessage = "Vĩ độ điểm lấy hàng phải nằm trong khoảng -90 đến 90.")]
    public decimal? PickupLatitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Kinh độ điểm lấy hàng phải nằm trong khoảng -180 đến 180.")]
    public decimal? PickupLongitude { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn Tỉnh/Thành phố giao hàng.")]
    [Display(Name = "Tỉnh/Thành phố giao hàng")]
    public string DeliveryProvince { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng chi tiết.")]
    [StringLength(300)]
    [Display(Name = "Địa chỉ giao hàng chi tiết")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Range(-90, 90, ErrorMessage = "Vĩ độ điểm giao hàng phải nằm trong khoảng -90 đến 90.")]
    public decimal? DeliveryLatitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Kinh độ điểm giao hàng phải nằm trong khoảng -180 đến 180.")]
    public decimal? DeliveryLongitude { get; set; }

    [Range(0, 20000, ErrorMessage = "Quãng đường ước tính không hợp lệ.")]
    public decimal? EstimatedDistanceKm { get; set; }

    [Range(0, 50000, ErrorMessage = "Thời gian dự kiến không hợp lệ.")]
    public int? EstimatedDurationMinutes { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn thời gian lấy hàng.")]
    [Display(Name = "Thời gian lấy hàng")]
    public DateTime PickupTime { get; set; } = DateTime.Now.AddHours(4);

    [Required(ErrorMessage = "Vui lòng chọn thời gian giao dự kiến.")]
    [Display(Name = "Thời gian giao dự kiến")]
    public DateTime ExpectedDeliveryTime { get; set; } = DateTime.Now.AddDays(1);

    [Required(ErrorMessage = "Vui lòng nhập giá cước đề xuất (VNĐ).")]
    [Range(50000, 1000000000, ErrorMessage = "Giá cước phải từ 50.000 VNĐ trở lên.")]
    [Display(Name = "Giá cước đề xuất (VNĐ)")]
    public decimal OfferedPrice { get; set; }

    [StringLength(1000)]
    [Display(Name = "Ghi chú vận chuyển")]
    public string? Notes { get; set; }

    // 3. Yêu cầu phương tiện
    [Required(ErrorMessage = "Vui lòng chọn loại xe yêu cầu.")]
    [Display(Name = "Loại xe yêu cầu")]
    public int RequiredVehicleTypeId { get; set; }

    [Display(Name = "Kiểu thùng xe yêu cầu")]
    public int? RequiredBodyTypeId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tải trọng xe tối thiểu (tấn).")]
    [Range(0.1, 200, ErrorMessage = "Tải trọng tối thiểu từ 0.1 đến 200 tấn.")]
    [Display(Name = "Tải trọng xe tối thiểu (tấn)")]
    public decimal MinPayloadTons { get; set; }

    [Display(Name = "Kích thước Container (nếu yêu cầu)")]
    public int? RequiredContainerSizeFeet { get; set; }

    [Range(0.5, 30, ErrorMessage = "Chiều dài tối thiểu từ 0.5m đến 30m.")]
    [Display(Name = "Dài thùng tối thiểu (m)")]
    public decimal? MinLengthMeters { get; set; }

    [Range(0.5, 10, ErrorMessage = "Chiều rộng tối thiểu từ 0.5m đến 10m.")]
    [Display(Name = "Rộng thùng tối thiểu (m)")]
    public decimal? MinWidthMeters { get; set; }

    [Range(0.5, 10, ErrorMessage = "Chiều cao tối thiểu từ 0.5m đến 10m.")]
    [Display(Name = "Cao thùng tối thiểu (m)")]
    public decimal? MinHeightMeters { get; set; }

    [Range(0.5, 500, ErrorMessage = "Thể tích thùng tối thiểu từ 0.5 đến 500 m³.")]
    [Display(Name = "Thể tích thùng tối thiểu (m³)")]
    public decimal? MinVolumeM3 { get; set; }

    [StringLength(1000)]
    [Display(Name = "Các yêu cầu đặc biệt")]
    public string? SpecialRequirements { get; set; }

    public IEnumerable<SelectListItem> VehicleTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> BodyTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Provinces { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> CargoTypesList { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyCollection<int> ContainerSupportingTypeIds { get; set; } = Array.Empty<int>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpectedDeliveryTime <= PickupTime)
        {
            yield return new ValidationResult(
                "Thời gian giao dự kiến phải sau thời gian lấy hàng.",
                new[] { nameof(ExpectedDeliveryTime) });
        }

        if (!string.IsNullOrWhiteSpace(PickupProvince) && !VietnamProvinces.All.Contains(PickupProvince))
        {
            yield return new ValidationResult(
                "Tỉnh/Thành phố lấy hàng không nằm trong danh mục chuẩn.",
                new[] { nameof(PickupProvince) });
        }

        if (!string.IsNullOrWhiteSpace(DeliveryProvince) && !VietnamProvinces.All.Contains(DeliveryProvince))
        {
            yield return new ValidationResult(
                "Tỉnh/Thành phố giao hàng không nằm trong danh mục chuẩn.",
                new[] { nameof(DeliveryProvince) });
        }

        if (RequiredContainerSizeFeet.HasValue && RequiredContainerSizeFeet != 20 && RequiredContainerSizeFeet != 40 && RequiredContainerSizeFeet != 45)
        {
            yield return new ValidationResult(
                "Kích thước Container chỉ hỗ trợ 20 feet, 40 feet hoặc 45 feet.",
                new[] { nameof(RequiredContainerSizeFeet) });
        }

        if (PickupLatitude.HasValue != PickupLongitude.HasValue)
        {
            yield return new ValidationResult(
                "Tọa độ điểm lấy hàng phải có đủ cả Vĩ độ và Kinh độ.",
                new[] { nameof(PickupLatitude) });
        }

        if (DeliveryLatitude.HasValue != DeliveryLongitude.HasValue)
        {
            yield return new ValidationResult(
                "Tọa độ điểm giao hàng phải có đủ cả Vĩ độ và Kinh độ.",
                new[] { nameof(DeliveryLatitude) });
        }
    }
}
