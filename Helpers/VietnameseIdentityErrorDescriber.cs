using Microsoft.AspNetCore.Identity;
namespace WebBanHang.Helpers;
// Việt hóa các thông báo lỗi do ASP.NET Core Identity sinh ra
public class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => New(nameof(DefaultError), "Đã xảy ra lỗi không xác định.");
    public override IdentityError ConcurrencyFailure() => New(nameof(ConcurrencyFailure), "Dữ liệu đã bị thay đổi bởi người khác, vui lòng thử lại.");
    public override IdentityError PasswordMismatch() => New(nameof(PasswordMismatch), "Mật khẩu không đúng.");
    public override IdentityError InvalidToken() => New(nameof(InvalidToken), "Mã xác thực không hợp lệ hoặc đã hết hạn.");
    public override IdentityError RecoveryCodeRedemptionFailed() => New(nameof(RecoveryCodeRedemptionFailed), "Mã khôi phục không hợp lệ.");
    public override IdentityError LoginAlreadyAssociated() => New(nameof(LoginAlreadyAssociated), "Tài khoản đăng nhập ngoài này đã được liên kết với người dùng khác.");
    public override IdentityError InvalidUserName(string? userName) => New(nameof(InvalidUserName), $"Tên đăng nhập '{userName}' không hợp lệ.");
    public override IdentityError InvalidEmail(string? email) => New(nameof(InvalidEmail), $"Email '{email}' không hợp lệ.");
    public override IdentityError DuplicateUserName(string userName) => New(nameof(DuplicateUserName), $"Tên đăng nhập '{userName}' đã được sử dụng.");
    public override IdentityError DuplicateEmail(string email) => New(nameof(DuplicateEmail), $"Email '{email}' đã được sử dụng.");
    public override IdentityError InvalidRoleName(string? role) => New(nameof(InvalidRoleName), $"Tên vai trò '{role}' không hợp lệ.");
    public override IdentityError DuplicateRoleName(string role) => New(nameof(DuplicateRoleName), $"Vai trò '{role}' đã tồn tại.");
    public override IdentityError UserAlreadyHasPassword() => New(nameof(UserAlreadyHasPassword), "Người dùng đã có mật khẩu.");
    public override IdentityError UserLockoutNotEnabled() => New(nameof(UserLockoutNotEnabled), "Tài khoản này không bật chức năng khóa.");
    public override IdentityError UserAlreadyInRole(string role) => New(nameof(UserAlreadyInRole), $"Người dùng đã thuộc vai trò '{role}'.");
    public override IdentityError UserNotInRole(string role) => New(nameof(UserNotInRole), $"Người dùng không thuộc vai trò '{role}'.");
    public override IdentityError PasswordTooShort(int length) => New(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => New(nameof(PasswordRequiresUniqueChars), $"Mật khẩu phải có ít nhất {uniqueChars} ký tự khác nhau.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => New(nameof(PasswordRequiresNonAlphanumeric), "Mật khẩu phải có ít nhất một ký tự đặc biệt.");
    public override IdentityError PasswordRequiresDigit() => New(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số (0-9).");
    public override IdentityError PasswordRequiresLower() => New(nameof(PasswordRequiresLower), "Mật khẩu phải có ít nhất một chữ thường (a-z).");
    public override IdentityError PasswordRequiresUpper() => New(nameof(PasswordRequiresUpper), "Mật khẩu phải có ít nhất một chữ hoa (A-Z).");
    private static IdentityError New(string code, string description) => new() { Code = code, Description = description };
}
