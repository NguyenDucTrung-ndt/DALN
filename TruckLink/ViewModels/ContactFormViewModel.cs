using System.ComponentModel.DataAnnotations;

namespace TruckLink.ViewModels;

/// <summary>
/// ViewModel cho biểu mẫu liên hệ hỗ trợ trên trang Liên hệ (Giai đoạn 2 - mức giao diện).
/// </summary>
public class ContactFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên hoặc tên đơn vị.")]
    [StringLength(120, ErrorMessage = "Họ và tên không được vượt quá 120 ký tự.")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(20, ErrorMessage = "Số điện thoại không vượt quá 20 ký tự.")]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn nhóm đối tượng.")]
    [Display(Name = "Bạn là")]
    public string RoleInterest { get; set; } = "Chủ hàng";

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề liên hệ.")]
    [StringLength(150, ErrorMessage = "Tiêu đề không vượt quá 150 ký tự.")]
    [Display(Name = "Tiêu đề")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung cần hỗ trợ.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Nội dung cần từ 10 đến 2000 ký tự.")]
    [Display(Name = "Nội dung")]
    public string Message { get; set; } = string.Empty;
}
