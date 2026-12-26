using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebBanHang.Models;
namespace WebBanHang.Areas.Identity.Pages.Account.Manage;
// Người dùng tự xem và sửa họ tên, số điện thoại, địa chỉ của mình
[Authorize]
public class IndexModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) : PageModel
{
    public string? Email { get; set; }
    [TempData]
    public string? StatusMessage { get; set; }
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
        [Display(Name = "Họ tên")]
        public string FullName { get; set; } = string.Empty;
        [RegularExpression(@"^\+?[0-9 .-]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string? PhoneNumber { get; set; }
        [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự")]
        [Display(Name = "Địa chỉ")]
        public string? Address { get; set; }
    }
    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        Email = user.Email;
        Input = new InputModel { FullName = user.FullName ?? string.Empty, PhoneNumber = user.PhoneNumber, Address = user.Address };
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        Email = user.Email;
        if (!ModelState.IsValid) return Page();
        user.FullName = Input.FullName.Trim();
        user.PhoneNumber = Input.PhoneNumber?.Trim();
        user.Address = Input.Address?.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }
        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Đã lưu thông tin";
        return RedirectToPage();
    }
}
