using System.ComponentModel.DataAnnotations;

namespace TruckLink.ViewModels;

/// <summary>
/// ViewModel cho màn hình đăng nhập ở mức giao diện (Giai đoạn 2).
/// Nghiệp vụ xác thực ASP.NET Core Identity sẽ được tích hợp ở Giai đoạn 4.
/// </summary>
public class LoginUiViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Ghi nhớ đăng nhập")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
