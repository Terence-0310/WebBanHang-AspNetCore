using Microsoft.AspNetCore.Mvc;
using WebBanHang.Services;
namespace WebBanHang.ViewComponents;
// Số lượng sản phẩm trong giỏ, hiển thị trên menu của mọi trang
public class CartSummaryViewComponent(ICartService cartService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() => View(await cartService.CountAsync());
}
