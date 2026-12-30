using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Services;
public class CartService(ApplicationDbContext context, IHttpContextAccessor accessor,
    IProductRepository productRepository, ICouponRepository couponRepository) : ICartService
{
    private ISession Session => accessor.HttpContext!.Session;
    private string? UserId => accessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier);
    public async Task<ShoppingCart> GetAsync()
    {
        var guestCart = Session.GetObjectFromJson<ShoppingCart>(SD.SessionCart);
        if (UserId is null) return guestCart ?? new ShoppingCart();
        var cart = await LoadUserCartAsync(UserId);
        if (guestCart is null) return cart;
        // Vừa đăng nhập: gộp giỏ đã chọn lúc chưa đăng nhập vào giỏ của tài khoản.
        // Nếu tổng vượt tồn kho, RefreshAsync sẽ giảm lại và báo cho khách.
        foreach (var item in guestCart.Items) cart.AddItem(item);
        cart.CouponCode = guestCart.CouponCode ?? cart.CouponCode;
        await SaveAsync(cart);
        Session.Remove(SD.SessionCart);
        return cart;
    }
    public async Task SaveAsync(ShoppingCart cart)
    {
        if (cart.Items.Count == 0) await ClearAsync();
        else if (UserId is null) Session.SetObjectAsJson(SD.SessionCart, cart);
        else await SaveUserCartAsync(UserId, cart);
    }
    public async Task ClearAsync()
    {
        Session.Remove(SD.SessionCart);
        if (UserId is string userId)
            await context.UserCarts.Where(c => c.UserId == userId).ExecuteDeleteAsync();   // các dòng con xóa theo (cascade)
    }
    public async Task<int> CountAsync()
    {
        if (UserId is not string userId || Session.GetString(SD.SessionCart) is not null)
            return (await GetAsync()).TotalQuantity;
        return await context.UserCartItems.Where(i => i.UserId == userId).SumAsync(i => i.Quantity);
    }
    public async Task<List<string>> RefreshAsync(ShoppingCart cart)
    {
        var changes = new List<string>();
        if (cart.Items.Count == 0) return changes;
        var products = (await productRepository.GetByIdsAsync(cart.Items.Select(i => i.ProductId))).ToDictionary(p => p.Id);
        foreach (var item in cart.Items.ToList())
        {
            if (!products.TryGetValue(item.ProductId, out var product) || product.Stock == 0)
            {
                cart.Items.Remove(item);
                changes.Add($"{item.Name} đã hết hàng hoặc ngừng bán nên được bỏ khỏi giỏ");
                continue;
            }
            if (item.Price != product.Price)
                changes.Add($"{product.Name} đổi giá từ {item.Price.ToVnd()} thành {product.Price.ToVnd()}");
            if (item.Quantity > product.Stock)
            {
                changes.Add($"{product.Name} chỉ còn {product.Stock} sản phẩm, số lượng đã được giảm");
                item.Quantity = product.Stock;
            }
            item.Name = product.Name;
            item.ImageUrl = product.ImageUrl;
            item.Price = product.Price;
            item.Stock = product.Stock;
        }
        cart.Discount = 0;
        if (cart.CouponCode is not null && cart.Items.Count > 0)
        {
            var coupon = await couponRepository.GetByCodeAsync(cart.CouponCode);
            var error = coupon is null ? "không tồn tại" : await couponRepository.GetErrorAsync(coupon, cart.Subtotal, UserId);
            if (error is null) cart.Discount = coupon!.CalculateDiscount(cart.Subtotal);
            else
            {
                changes.Add($"Mã {cart.CouponCode} {error} nên đã được gỡ");
                cart.CouponCode = null;
            }
        }
        if (changes.Count > 0) await SaveAsync(cart);
        return changes;
    }
    private async Task<ShoppingCart> LoadUserCartAsync(string userId)
        // Bỏ qua filter để vẫn đọc được tên sản phẩm đã ngừng bán và báo cho khách
        => await context.UserCarts.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new ShoppingCart
            {
                CouponCode = c.CouponCode,
                Items = c.Items.OrderBy(i => i.Id).Select(i => new CartItem
                {
                    ProductId = i.ProductId, Name = i.Product!.Name, ImageUrl = i.Product.ImageUrl,
                    Price = i.Price, Quantity = i.Quantity, Stock = i.Product.Stock
                }).ToList()
            })
            .FirstOrDefaultAsync() ?? new ShoppingCart();
    private async Task SaveUserCartAsync(string userId, ShoppingCart cart)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var saved = await context.UserCarts.IgnoreQueryFilters().Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.UserId == userId);
                if (saved is null) context.UserCarts.Add(saved = new UserCart { UserId = userId });
                saved.CouponCode = cart.CouponCode;
                saved.Items.RemoveAll(i => cart.Find(i.ProductId) is null);
                foreach (var item in cart.Items)
                {
                    var line = saved.Items.FirstOrDefault(i => i.ProductId == item.ProductId);
                    if (line is null) saved.Items.Add(line = new UserCartItem { ProductId = item.ProductId });
                    line.Quantity = item.Quantity;
                    line.Price = item.Price;
                }
                await context.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException) when (attempt < 5)
            {
                // Hai tab cùng sửa một giỏ (trùng khóa hoặc dòng vừa bị xóa): đọc lại rồi lưu lần nữa
                context.ChangeTracker.Clear();
            }
        }
    }
}
