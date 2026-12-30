using WebBanHang.Models;
namespace WebBanHang.Areas.Admin.Models;
public class OrderListViewModel
{
    public List<Order> Orders { get; set; } = [];
    public string? Keyword { get; set; }
    public OrderStatus? Status { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalItems { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}
