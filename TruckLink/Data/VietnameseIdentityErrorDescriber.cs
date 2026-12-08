using Microsoft.AspNetCore.Identity;

namespace TruckLink.Data;

/// <summary>
/// Chuẩn hóa thông báo lỗi ASP.NET Core Identity sang tiếng Việt có dấu.
/// </summary>
public class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) => new()
    {
        Code = nameof(DuplicateEmail),
        Description = $"Email '{email}' đã được sử dụng cho một tài khoản khác."
    };

    public override IdentityError DuplicateUserName(string userName) => new()
    {
        Code = nameof(DuplicateUserName),
        Description = $"Tên đăng nhập '{userName}' đã tồn tại."
    };

    public override IdentityError PasswordTooShort(int length) => new()
    {
        Code = nameof(PasswordTooShort),
        Description = $"Mật khẩu phải có tối thiểu {length} ký tự."
    };

    public override IdentityError PasswordRequiresDigit() => new()
    {
        Code = nameof(PasswordRequiresDigit),
        Description = "Mật khẩu phải chứa ít nhất một chữ số (0-9)."
    };

    public override IdentityError PasswordRequiresLower() => new()
    {
        Code = nameof(PasswordRequiresLower),
        Description = "Mật khẩu phải chứa ít nhất một chữ cái viết thường (a-z)."
    };

    public override IdentityError PasswordRequiresUpper() => new()
    {
        Code = nameof(PasswordRequiresUpper),
        Description = "Mật khẩu phải chứa ít nhất một chữ cái viết hoa (A-Z)."
    };

    public override IdentityError PasswordRequiresNonAlphanumeric() => new()
    {
        Code = nameof(PasswordRequiresNonAlphanumeric),
        Description = "Mật khẩu phải chứa ít nhất một ký tự đặc biệt."
    };
}
