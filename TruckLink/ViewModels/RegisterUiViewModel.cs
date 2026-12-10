using System.ComponentModel.DataAnnotations;

namespace TruckLink.ViewModels;

/// <summary>
/// ViewModel cho màn hình đăng ký tài khoản ở mức giao diện (Giai đoạn 2).
/// Chỉ hỗ trợ chọn vai trò Tài xế (Driver) hoặc Chủ hàng (Shipper).
/// </summary>
public class RegisterUiViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng chọn loại tài khoản.")]
    [Display(Name = "Loại tài khoản")]
    public string SelectedRole { get; set; } = "Shipper";

    [Required(ErrorMessage = "Vui lòng nhập họ tên hoặc tên doanh nghiệp.")]
    [StringLength(150, ErrorMessage = "Thông tin này không vượt quá 150 ký tự.")]
    [Display(Name = "Họ và tên / Tên doanh nghiệp")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(20, ErrorMessage = "Số điện thoại không vượt quá 20 ký tự.")]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không đúng định dạng.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Địa chỉ không vượt quá 300 ký tự.")]
    [Display(Name = "Địa chỉ")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SelectedRole != "Shipper")
        {
            yield return new ValidationResult(
                "Cổng đăng ký công khai chỉ mở cho Khách hàng (Chủ hàng). Tài xế nhân viên công ty được cấp tài khoản từ Quản trị viên.",
                new[] { nameof(SelectedRole) });
        }

        if (string.IsNullOrWhiteSpace(Address))
        {
            yield return new ValidationResult(
                "Khách hàng cần nhập địa chỉ giao dịch hoặc địa chỉ kho lấy hàng.",
                new[] { nameof(Address) });
        }
    }
}
