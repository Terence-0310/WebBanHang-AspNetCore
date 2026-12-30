using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Controllers;
// Trang dành cho khách hàng: xem sản phẩm, không cần đăng nhập
public class HomeController(IProductRepository productRepository, ICategoryRepository categoryRepository,
    ICouponRepository couponRepository) : Controller
{
    private const int PageSize = 8;
    // GET: /?keyword=...&categoryId=...&price=...&sort=...&page=...
    public async Task<IActionResult> Index(string? keyword, int? categoryId, string? price, string? sort, int page = 1)
    {
        if (page < 1) page = 1;
        if (ProductListViewModel.FindPriceRange(price) is null) price = null;
        if (!ProductListViewModel.SortOptions.Any(o => o.Key == sort)) sort = null;
        var (items, total) = await productRepository.SearchPagedAsync(keyword, categoryId, page, PageSize, sort ?? "newest", price);
        // Banner và danh mục chỉ hiện ở trang đầu khi khách chưa lọc hay tìm kiếm
        var isLanding = string.IsNullOrWhiteSpace(keyword) && categoryId is null && price is null && sort is null && page == 1;
        ViewBag.CategoryName = categoryId is null ? null : (await categoryRepository.GetByIdAsync(categoryId.Value))?.Name;
        // Phiếu giảm giá ở đầu trang: mã tặng riêng hoặc mã cho đơn đầu tiên được ưu tiên
        if (isLanding) ViewBag.Offer = (await couponRepository.GetOffersAsync(User.FindFirstValue(ClaimTypes.NameIdentifier))).FirstOrDefault();
        return View(new ProductListViewModel
        {
            Products = items, Keyword = keyword, CategoryId = categoryId, Price = price, Sort = sort,
            Showcase = isLanding ? await categoryRepository.GetShowcaseAsync() : [],
            CurrentPage = page, PageSize = PageSize, TotalItems = total
        });
    }
    public async Task<IActionResult> Details(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        if (product is null) return NotFound();
        ViewBag.Related = await productRepository.GetRelatedAsync(product, 4);
        return View(product);
    }
    // Gợi ý khi gõ vào ô tìm kiếm: trả về đoạn HTML nhỏ
    public async Task<IActionResult> Suggest(string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword) || keyword.Trim().Length < 2) return Content("");
        var (items, total) = await productRepository.SearchPagedAsync(keyword, null, 1, 5);
        return PartialView("_SearchSuggestions", new ProductListViewModel { Products = items, Keyword = keyword.Trim(), TotalItems = total });
    }
    // Trang hiển thị cho các mã lỗi 404, 403, 400... (xem UseStatusCodePagesWithReExecute trong Program.cs)
    public IActionResult StatusPage(int code) => View(code);
    public IActionResult Contact() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
