using System.ComponentModel.DataAnnotations;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Shipper.ViewModels;

public class ShipperProfileViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên người đại diện.")]
    [StringLength(150)]
    [Display(Name = "Họ và tên người đại diện")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Tên cá nhân / Doanh nghiệp")]
    public string? CompanyName { get; set; }

    [Display(Name = "Loại hình")]
    public ShipperType ShipperType { get; set; } = ShipperType.Individual;

    [StringLength(30)]
    [Display(Name = "Mã số thuế (nếu là doanh nghiệp)")]
    public string? TaxCode { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(20)]
    [Display(Name = "Số điện thoại liên hệ")]
    public string ContactPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao dịch.")]
    [StringLength(300)]
    [Display(Name = "Địa chỉ giao dịch / kho hàng")]
    public string BusinessAddress { get; set; } = string.Empty;

    [Display(Name = "Ảnh đại diện mới")]
    public IFormFile? AvatarFile { get; set; }

    public string? CurrentAvatarUrl { get; set; }
    public AccountVerificationStatus VerificationStatus { get; set; }
    public string? RejectionReason { get; set; }
    public decimal AverageRating { get; set; }
}
