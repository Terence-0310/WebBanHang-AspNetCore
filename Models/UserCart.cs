using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebBanHang.Models;
// Giỏ hàng của khách đã đăng nhập: mỗi tài khoản một giỏ, còn nguyên khi đổi máy hoặc đăng nhập lại
public class UserCart
{
    [Key]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    [StringLength(20)]
    public string? CouponCode { get; set; }
    public List<UserCartItem> Items { get; set; } = [];
}
public class UserCartItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    // Giá khách đã thấy, để báo khi sản phẩm đổi giá
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
}
