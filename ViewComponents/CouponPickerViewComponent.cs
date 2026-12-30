using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Repositories;
namespace WebBanHang.ViewComponents;
// Các mã khách có thể chọn ngay ở trang giỏ hàng và trang đặt hàng
public class CouponPickerViewComponent(ICouponRepository couponRepository) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(decimal subtotal, bool checkout)
    {
        ViewBag.Checkout = checkout;
        var offers = await couponRepository.GetOffersAsync(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), subtotal);
        // Mã dùng được đứng trước, giảm nhiều đứng trước
        return View(offers.OrderBy(o => o.Note is not null).ThenByDescending(o => o.Coupon.CalculateDiscount(subtotal)).ToList());
    }
}
