using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebBanHang.Models;
public class OrderDetail
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    // Sản phẩm đã có trong đơn không xóa vĩnh viễn được (DeleteBehavior.Restrict); null chỉ có thể gặp ở dữ liệu cũ
    public int? ProductId { get; set; }
    public Product? Product { get; set; }
    // Chép lại tên và giá lúc mua: sau này sản phẩm đổi giá, đơn hàng cũ không bị đổi theo
    [Required, StringLength(100)]
    public string ProductName { get; set; } = string.Empty;
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    [NotMapped]
    public decimal Total => Price * Quantity;
}
