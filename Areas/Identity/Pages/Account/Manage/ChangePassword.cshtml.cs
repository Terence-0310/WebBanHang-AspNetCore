using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebBanHang.Models;
namespace WebBanHang.Areas.Identity.Pages.Account.Manage;
[Authorize]
public class ChangePasswordModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) : PageModel
{
    // Tài khoản đăng nhập bằng Google chưa có mật khẩu: chỉ cần đặt mật khẩu mới
    public bool HasPassword { get; set; }
    [TempData]
    public string? StatusMessage { get; set; }
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string? OldPassword { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có từ 6 đến 100 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; } = string.Empty;
    }
    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        HasPassword = await userManager.HasPasswordAsync(user);
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        HasPassword = await userManager.HasPasswordAsync(user);
        if (HasPassword && string.IsNullOrEmpty(Input.OldPassword))
            ModelState.AddModelError("Input.OldPassword", "Vui lòng nhập mật khẩu hiện tại");
        if (!ModelState.IsValid) return Page();
        var result = HasPassword
            ? await userManager.ChangePasswordAsync(user, Input.OldPassword!, Input.NewPassword)
            : await userManager.AddPasswordAsync(user, Input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code == nameof(IdentityErrorDescriber.PasswordMismatch) ? "Input.OldPassword" : "Input.NewPassword", error.Description);
            return Page();
        }
        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Đã đổi mật khẩu";
        return RedirectToPage();
    }
}
