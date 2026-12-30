using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
using WebBanHang.Services;
namespace WebBanHang.Controllers;
// Thêm vào giỏ không cần đăng nhập; chỉ khi đặt hàng mới yêu cầu đăng nhập
public class ShoppingCartController(IProductRepository productRepository, ICouponRepository couponRepository,
    ICartService cartService, IOrderService orderService, SePayOptions sePay, VnPayOptions vnPay,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var cart = await cartService.GetAsync();
        ViewBag.Changes = await cartService.RefreshAsync(cart);
        return View(cart);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1, bool buyNow = false)
    {
        var product = await productRepository.GetByIdAsync(productId);
        if (product is null) return NotFound();
        var cart = await cartService.GetAsync();
        var inCart = cart.Find(productId)?.Quantity ?? 0;
        string? error = null;
        if (!ModelState.IsValid || quantity < 1)
            error = "Số lượng không hợp lệ";
        else if (quantity > product.Stock - inCart)
            error = product.Stock == 0 ? $"{product.Name} đã hết hàng"
                : $"{product.Name} chỉ còn {product.Stock} sản phẩm" + (inCart > 0 ? $", giỏ đã có {inCart}" : "");
        else
        {
            cart.AddItem(new CartItem
            {
                ProductId = product.Id, Name = product.Name, ImageUrl = product.ImageUrl,
                Price = product.Price, Quantity = quantity, Stock = product.Stock
            });
            await cartService.SaveAsync(cart);
        }
        // JavaScript gửi kèm header này để thêm vào giỏ mà không rời trang đang xem;
        // khi JavaScript không chạy, form vẫn hoạt động bằng cách chuyển sang trang giỏ hàng
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = error is null, message = error ?? $"Đã thêm {product.Name} vào giỏ", count = cart.TotalQuantity });
        if (error is not null) TempData["Error"] = error;
        else if (buyNow) return RedirectToAction(nameof(Checkout));
        else TempData["Message"] = $"Đã thêm {product.Name} vào giỏ";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCart(int productId, int? quantity)
    {
        var cart = await cartService.GetAsync();
        var item = cart.Find(productId);
        if (item is not null && ModelState.IsValid && quantity == 0)   // số lượng 0: xóa khỏi giỏ
        {
            cart.RemoveItem(productId);
            await cartService.SaveAsync(cart);
            TempData["Message"] = $"Đã xóa {item.Name} khỏi giỏ";
            return RedirectToAction(nameof(Index));
        }
        var product = await productRepository.GetByIdAsync(productId);
        if (item is null || product is null) return RedirectToAction(nameof(Index));
        if (!ModelState.IsValid || quantity is not > 0)
            TempData["Error"] = "Số lượng không hợp lệ";
        else if (quantity > product.Stock)
            TempData["Error"] = $"{product.Name} chỉ còn {product.Stock} sản phẩm";
        else
        {
            item.Quantity = quantity.Value;
            await cartService.SaveAsync(cart);
        }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromCart(int productId)
    {
        var cart = await cartService.GetAsync();
        cart.RemoveItem(productId);
        await cartService.SaveAsync(cart);
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        await cartService.ClearAsync();
        return RedirectToAction(nameof(Index));
    }
    // Ô nhập mã có ở cả trang giỏ hàng và trang đặt hàng (checkout = true): xong thì quay lại đúng trang đó
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string? code, bool checkout = false)
    {
        var page = checkout ? nameof(Checkout) : nameof(Index);
        var cart = await cartService.GetAsync();
        var changes = await cartService.RefreshAsync(cart);
        if (changes.Count > 0) TempData["Error"] = string.Join(". ", changes);   // giá hoặc tồn kho vừa đổi: báo cho khách trước
        else if (cart.Items.Count == 0) TempData["Error"] = "Hãy thêm sản phẩm vào giỏ trước khi dùng mã giảm giá";
        if (cart.Items.Count == 0 || changes.Count > 0) return RedirectToAction(cart.Items.Count == 0 ? nameof(Index) : page);
        var normalized = Coupon.Normalize(code);
        var coupon = normalized == "" ? null : await couponRepository.GetByCodeAsync(normalized);
        if (normalized == "") TempData["Error"] = "Vui lòng nhập mã giảm giá";
        else if (coupon is null) TempData["Error"] = "Mã giảm giá không tồn tại";
        else if (await couponRepository.GetErrorAsync(coupon, cart.Subtotal, userManager.GetUserId(User)) is string error) TempData["Error"] = $"Mã {coupon.Code} {error}";
        else
        {
            cart.CouponCode = coupon.Code;   // số tiền giảm được tính lại mỗi lần mở giỏ
            await cartService.SaveAsync(cart);
            TempData["Message"] = $"Đã áp dụng mã {coupon.Code}";
        }
        return RedirectToAction(page);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCoupon(bool checkout = false)
    {
        var cart = await cartService.GetAsync();
        cart.CouponCode = null;
        await cartService.SaveAsync(cart);
        return RedirectToAction(checkout ? nameof(Checkout) : nameof(Index));
    }
    [Authorize]
    public async Task<IActionResult> Checkout()
    {
        var cart = await cartService.GetAsync();
        var changes = await cartService.RefreshAsync(cart);
        if (cart.Items.Count == 0 || changes.Count > 0)
        {
            // Giỏ vừa thay đổi: cho khách xem lại trước khi điền thông tin
            TempData["Error"] = changes.Count > 0 ? string.Join(". ", changes) : "Giỏ hàng đang trống";
            return RedirectToAction(nameof(Index));
        }
        var user = await userManager.GetUserAsync(User);
        return View(new CheckoutViewModel   // điền sẵn thông tin từ tài khoản
        {
            CustomerName = user?.FullName ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty,
            ShippingAddress = user?.Address ?? string.Empty,
            Cart = cart
        });
    }
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var userId = userManager.GetUserId(User);
        if (userId is null) return Challenge();
        var cart = await cartService.GetAsync();
        // Kiểm tra lại giá, tồn kho và mã giảm giá; nếu có thay đổi thì khách phải bấm đặt hàng lần nữa để đồng ý
        foreach (var change in await cartService.RefreshAsync(cart))
            ModelState.AddModelError(string.Empty, change);
        if (cart.Items.Count == 0)
        {
            TempData["Error"] = "Không còn sản phẩm nào trong giỏ để đặt hàng";
            return RedirectToAction(nameof(Index));
        }
        model.Cart = cart;
        // Tổng tiền khác với lúc khách xem (ví dụ giỏ vừa được sửa ở tab khác)
        if (ModelState.IsValid && model.ExpectedTotal != cart.TotalPrice)
            ModelState.AddModelError(string.Empty, $"Tổng tiền hiện là {cart.TotalPrice.ToVnd()}. Vui lòng kiểm tra rồi xác nhận lại");
        if (model.PaymentMethod == PaymentMethod.BankTransfer && !sePay.IsEnabled)
            ModelState.AddModelError(nameof(model.PaymentMethod), "Cửa hàng chưa nhận chuyển khoản");
        if (model.PaymentMethod == PaymentMethod.VnPay && !vnPay.IsEnabled)
            ModelState.AddModelError(nameof(model.PaymentMethod), "Cửa hàng chưa nhận thanh toán VNPay");
        if (!ModelState.IsValid) return View(model);
        var result = await orderService.PlaceOrderAsync(userId, model, cart);
        if (result.OrderId is null)
        {
            TempData["Error"] = result.Error;   // trang giỏ hàng sẽ tự cập nhật giá và số lượng mới
            return RedirectToAction(nameof(Index));
        }
        // Đơn trả trước: Pay hiện mã QR hoặc chuyển sang VNPay, còn đơn không cần trả trước thì đến thẳng trang hoàn tất
        return model.PaymentMethod != PaymentMethod.Cod
            ? RedirectToAction("Pay", "Payment", new { id = result.OrderId })
            : RedirectToAction(nameof(OrderCompleted), new { id = result.OrderId });
    }
    [Authorize]
    public async Task<IActionResult> OrderCompleted(int id)
    {
        var order = await orderService.GetByIdAsync(id, userManager.GetUserId(User) ?? string.Empty);
        if (order is null) return NotFound();
        return order.AwaitingPayment ? RedirectToAction("Pay", "Payment", new { id }) : View(order);
    }
}
