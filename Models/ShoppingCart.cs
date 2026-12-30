namespace WebBanHang.Models;
// Giỏ hàng dùng trong Controller và View; CartService lo việc lưu vào Session hay CSDL
public class ShoppingCart
{
    public List<CartItem> Items { get; set; } = [];
    public string? CouponCode { get; set; }
    public decimal Discount { get; set; }   // được tính lại trong CartService.RefreshAsync
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public decimal Subtotal => Items.Sum(i => i.Total);
    public decimal TotalPrice => Subtotal - Discount;
    public CartItem? Find(int productId) => Items.FirstOrDefault(i => i.ProductId == productId);
    public void AddItem(CartItem item)
    {
        var existing = Find(item.ProductId);
        if (existing is null) Items.Add(item);
        else existing.Quantity += item.Quantity;   // đã có trong giỏ: cộng dồn số lượng
    }
    public void RemoveItem(int productId) => Items.RemoveAll(i => i.ProductId == productId);
}
