using WebBanHang.Models;
namespace WebBanHang.Services;
// Controller không cần biết giỏ hàng nằm ở Session (khách vãng lai) hay CSDL (đã đăng nhập)
public interface ICartService
{
    Task<ShoppingCart> GetAsync();
    Task SaveAsync(ShoppingCart cart);
    Task ClearAsync();
    Task<int> CountAsync();
    // Đồng bộ giá, tồn kho, mã giảm giá với CSDL; trả về các thay đổi cần báo cho khách
    Task<List<string>> RefreshAsync(ShoppingCart cart);
}
