using System.ComponentModel.DataAnnotations;
namespace WebBanHang.Models;
// Mỗi việc xảy ra với đơn hàng là một dòng, chỉ thêm chứ không sửa, xóa
public class OrderHistory
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [Required, StringLength(100)]
    public string Action { get; set; } = string.Empty;
    [StringLength(250)]
    public string? Note { get; set; }
    // Chép lại email người thực hiện để tài khoản bị xóa vẫn còn dấu vết; null: hệ thống tự làm
    [StringLength(256)]
    public string? Actor { get; set; }
}
