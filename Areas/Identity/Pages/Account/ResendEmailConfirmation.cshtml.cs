using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Areas.Identity.Pages.Account;
[AllowAnonymous]
public class ResendEmailConfirmationModel(UserManager<ApplicationUser> userManager, IEmailSender emailSender, ILogger<ResendEmailConfirmationModel> logger) : PageModel
{
    public bool Sent { get; set; }
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;
    }
    public void OnGet() { }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await userManager.FindByEmailAsync(Input.Email);
        if (user is not null && !await userManager.IsEmailConfirmedAsync(user))
        {
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await userManager.GenerateEmailConfirmationTokenAsync(user)));
            var url = Url.Page("/Account/ConfirmEmail", null, new { area = "Identity", userId = user.Id, code }, Request.Scheme)!;
            try
            {
                await emailSender.SendEmailAsync(Input.Email, "Xác nhận tài khoản Nova Store",
                    EmailTemplate.Build($"Chào {user.FullName}", "Bấm nút dưới đây để kích hoạt tài khoản rồi đăng nhập.", "Kích hoạt tài khoản", url));
            }
            catch (Exception e)
            {
                logger.LogError(e, "Không gửi được email xác nhận");
                ModelState.AddModelError(string.Empty, "Chưa gửi được email. Vui lòng thử lại sau ít phút.");
                return Page();
            }
        }
        Sent = true;   // luôn báo như nhau để không lộ email nào đã đăng ký
        return Page();
    }
}
