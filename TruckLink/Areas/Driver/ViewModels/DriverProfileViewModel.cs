using System.ComponentModel.DataAnnotations;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.ViewModels;

public class DriverProfileViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(150)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(20)]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Địa chỉ thường trú")]
    public string? Address { get; set; }

    [StringLength(20)]
    [Display(Name = "Số CMND / CCCD")]
    public string? IdentityNumber { get; set; }

    [StringLength(30)]
    [Display(Name = "Số Giấy phép lái xe")]
    public string? LicenseNumber { get; set; }

    [StringLength(10)]
    [Display(Name = "Hạng bằng lái (B2, C, FC...)")]
    public string? LicenseClass { get; set; }

    [Display(Name = "Ngày hết hạn GPLX")]
    [DataType(DataType.Date)]
    public DateOnly? LicenseExpiryDate { get; set; }

    [Range(0, 60, ErrorMessage = "Số năm kinh nghiệm phải từ 0 đến 60.")]
    [Display(Name = "Số năm kinh nghiệm")]
    public int? YearsOfExperience { get; set; }

    [Display(Name = "Ảnh đại diện mới")]
    public IFormFile? AvatarFile { get; set; }

    public string? CurrentAvatarUrl { get; set; }
    public AccountVerificationStatus VerificationStatus { get; set; }
    public string? RejectionReason { get; set; }
    public int CompletedTripsCount { get; set; }
    public decimal AverageRating { get; set; }

    public IReadOnlyList<DriverDocument> Documents { get; set; } = Array.Empty<DriverDocument>();
}
