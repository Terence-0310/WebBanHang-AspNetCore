namespace WebBanHang.Models;
public record PriceRange(string Key, string Label, decimal Min, decimal? Max);
public class ProductListViewModel
{
    public IEnumerable<Product> Products { get; set; } = [];
    public string? Keyword { get; set; }
    public int? CategoryId { get; set; }
    public string? Sort { get; set; }
    public string? Price { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 8;
    public int TotalItems { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
    // Chỉ dùng ở trang chủ khi chưa lọc: mỗi danh mục kèm một sản phẩm nổi bật
    public List<CategoryShowcase> Showcase { get; set; } = [];

    // Các lựa chọn trên thanh lọc; URL chỉ chứa Key nên giá trị lạ sẽ bị bỏ qua
    public static readonly PriceRange[] PriceRanges =
    [
        new("duoi-5", "Dưới 5 triệu", 0, 5_000_000),
        new("5-20", "5 – 20 triệu", 5_000_000, 20_000_000),
        new("20-30", "20 – 30 triệu", 20_000_000, 30_000_000),
        new("tren-30", "Từ 30 triệu", 30_000_000, null)
    ];
    public static readonly (string Key, string Label)[] SortOptions =
        [("newest", "Mới nhất"), ("price-asc", "Giá thấp đến cao"), ("price-desc", "Giá cao đến thấp"), ("name", "Tên A–Z")];
    public static PriceRange? FindPriceRange(string? key) => PriceRanges.FirstOrDefault(r => r.Key == key);
}
