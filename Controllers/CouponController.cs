using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Repositories;
namespace WebBanHang.Controllers;
// Trang "Mã giảm giá": mã chung của cửa hàng và mã tặng riêng cho người đang đăng nhập
public class CouponController(ICouponRepository couponRepository) : Controller
{
    public async Task<IActionResult> Index()
        => View(await couponRepository.GetOffersAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)));
}
