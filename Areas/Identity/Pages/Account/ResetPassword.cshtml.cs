using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Areas.Identity.Pages.Account;
// Mở từ liên kết trong email quên mật khẩu
[AllowAnonymous]
public class ResetPasswordModel(UserManager<ApplicationUser> userManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có từ 6 đến 100 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; } = string.Empty;
        [Required]
        public string Code { get; set; } = string.Empty;
    }
    public IActionResult OnGet(string? code)
    {
        if (string.IsNullOrEmpty(code)) return RedirectToPage("./ForgotPassword");
        Input.Code = code;
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await userManager.FindByEmailAsync(Input.Email);
        string? token = null;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Code)); }
        catch (FormatException) { }
        // Email không tồn tại và liên kết hỏng báo như nhau để không lộ email nào đã đăng ký
        var result = user is null || token is null
            ? IdentityResult.Failed(new VietnameseIdentityErrorDescriber().InvalidToken())
            : await userManager.ResetPasswordAsync(user, token, Input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code.StartsWith("Password") ? "Input.NewPassword" : string.Empty, error.Description);
            return Page();
        }
        TempData["StatusMessage"] = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
        TempData["ConfirmedEmail"] = user!.Email;
        return RedirectToPage("./Login");
    }
}
