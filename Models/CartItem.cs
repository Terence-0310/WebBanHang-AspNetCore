namespace WebBanHang.Models;
// Một dòng trong giỏ hàng (khách vãng lai: lưu trong Session; đã đăng nhập: bảng UserCartItems)
public class CartItem
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }   // giá khách đang nhìn thấy, được kiểm tra lại khi đặt hàng
    public int Quantity { get; set; }
    public int Stock { get; set; }       // tồn kho ở lần đọc gần nhất, dùng để giới hạn ô số lượng
    public decimal Total => Price * Quantity;
}
