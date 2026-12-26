using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using WebBanHang.Models;
namespace WebBanHang.Areas.Identity.Pages.Account;
// Mở từ liên kết trong email: xác nhận xong chuyển thẳng đến trang đăng nhập với email điền sẵn
[AllowAnonymous]
public class ConfirmEmailModel(UserManager<ApplicationUser> userManager) : PageModel
{
    public async Task<IActionResult> OnGetAsync(string? userId, string? code, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code)) return Page();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return Page();
        try { code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return Page(); }
        var result = await userManager.ConfirmEmailAsync(user, code);
        if (!result.Succeeded) return Page();
        TempData["StatusMessage"] = "Tài khoản đã kích hoạt. Nhập mật khẩu để đăng nhập.";
        TempData["ConfirmedEmail"] = user.Email;
        return RedirectToPage("./Login", new { returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }
}
