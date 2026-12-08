using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.ViewModels;

public class VehicleFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập biển số xe.")]
    [StringLength(20, ErrorMessage = "Biển số xe tối đa 20 ký tự.")]
    [Display(Name = "Biển số xe")]
    public string LicensePlate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại phương tiện.")]
    [Display(Name = "Loại phương tiện")]
    public int VehicleTypeId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn kiểu thùng xe.")]
    [Display(Name = "Kiểu thùng xe")]
    public int BodyTypeId { get; set; }

    [Display(Name = "Mức tải trọng tham khảo")]
    public int? LoadCapacityId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tải trọng chở hàng thực tế (tấn).")]
    [Range(0.1, 100, ErrorMessage = "Tải trọng phải từ 0.1 đến 100 tấn.")]
    [Display(Name = "Tải trọng cho phép (tấn)")]
    public decimal PayloadCapacityTons { get; set; }

    [Display(Name = "Kích thước Container (feet)")]
    public int? ContainerSizeFeet { get; set; }

    [Range(0.5, 30, ErrorMessage = "Chiều dài thùng từ 0.5m đến 30m.")]
    [Display(Name = "Chiều dài lòng thùng (m)")]
    public decimal? LengthMeters { get; set; }

    [Range(0.5, 10, ErrorMessage = "Chiều rộng thùng từ 0.5m đến 10m.")]
    [Display(Name = "Chiều rộng lòng thùng (m)")]
    public decimal? WidthMeters { get; set; }

    [Range(0.5, 10, ErrorMessage = "Chiều cao thùng từ 0.5m đến 10m.")]
    [Display(Name = "Chiều cao lòng thùng (m)")]
    public decimal? HeightMeters { get; set; }

    [Range(0.5, 500, ErrorMessage = "Thể tích chứa hàng từ 0.5 đến 500 m³.")]
    [Display(Name = "Thể tích chứa hàng (m³)")]
    public decimal? CargoVolumeM3 { get; set; }

    [StringLength(100)]
    [Display(Name = "Hãng xe")]
    public string? Brand { get; set; }

    [Range(1980, 2100, ErrorMessage = "Năm sản xuất không hợp lệ.")]
    [Display(Name = "Năm sản xuất")]
    public int? ManufactureYear { get; set; }

    [Display(Name = "Ngày hết hạn đăng kiểm")]
    [DataType(DataType.Date)]
    public DateOnly? InspectionExpiryDate { get; set; }

    [Display(Name = "Ảnh phương tiện")]
    public IFormFile? VehicleImageFile { get; set; }

    [Display(Name = "Giấy đăng ký xe (Cà vẹt)")]
    public IFormFile? RegistrationCertFile { get; set; }

    [Display(Name = "Giấy chứng nhận đăng kiểm")]
    public IFormFile? InspectionCertFile { get; set; }

    public string? ExistingVehicleImageUrl { get; set; }
    public bool HasExistingRegistrationCert { get; set; }
    public bool HasExistingInspectionCert { get; set; }
    public VehicleVerificationStatus VerificationStatus { get; set; } = VehicleVerificationStatus.Pending;

    public IEnumerable<SelectListItem> VehicleTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> BodyTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> LoadCapacities { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyCollection<int> ContainerSupportingTypeIds { get; set; } = Array.Empty<int>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ContainerSizeFeet.HasValue && ContainerSizeFeet != 20 && ContainerSizeFeet != 40 && ContainerSizeFeet != 45)
        {
            yield return new ValidationResult(
                "Kích thước Container chỉ hỗ trợ 20 feet, 40 feet hoặc 45 feet.",
                new[] { nameof(ContainerSizeFeet) });
        }
    }
}
