namespace WebBanHang.Models;
// Thực thể có thời gian tạo/cập nhật được gán tự động trong ApplicationDbContext.SaveChangesAsync
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
