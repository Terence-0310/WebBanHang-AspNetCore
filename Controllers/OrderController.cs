using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Models;
using WebBanHang.Services;
namespace WebBanHang.Controllers;
// Lịch sử đơn hàng: mỗi người chỉ xem được đơn của chính mình
[Authorize]
public class OrderController(IOrderService orderService, UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User) ?? string.Empty;
    public async Task<IActionResult> Index() => View(await orderService.GetByUserAsync(UserId));
    public async Task<IActionResult> Details(int id)
    {
        var order = await orderService.GetByIdAsync(id, UserId);
        return order is null ? NotFound() : View(order);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        if (await orderService.GetByIdAsync(id, UserId) is null) return NotFound();
        if (await orderService.CancelByCustomerAsync(id, UserId, User.Identity?.Name)) TempData["Message"] = "Đã hủy đơn hàng";
        else TempData["Error"] = "Đơn hàng đã được xử lý hoặc đã thanh toán nên không thể tự hủy. Vui lòng liên hệ cửa hàng";
        return RedirectToAction(nameof(Details), new { id });
    }
}
