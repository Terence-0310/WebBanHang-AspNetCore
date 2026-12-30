namespace WebBanHang.Models;
// Dữ liệu giới thiệu một danh mục ở trang chủ
public class CategoryShowcase
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public string? ImageUrl { get; set; }
    public Product? Featured { get; set; }   // sản phẩm cao cấp nhất còn hàng, hiện trên banner
}
