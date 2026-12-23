using Microsoft.AspNetCore.Mvc;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Controllers;
// Trang dành cho khách hàng: xem sản phẩm, không cần đăng nhập
public class HomeController(IProductRepository productRepository, ICategoryRepository categoryRepository) : Controller
{
    private const int PageSize = 8;
    // GET: /?keyword=...&categoryId=...&page=...
    public async Task<IActionResult> Index(string? keyword, int? categoryId, int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await productRepository.SearchPagedAsync(keyword, categoryId, page, PageSize);
        ViewBag.CategoryName = categoryId is null ? null : (await categoryRepository.GetByIdAsync(categoryId.Value))?.Name;
        return View(new ProductListViewModel
        {
            Products = items, Keyword = keyword, CategoryId = categoryId,
            CurrentPage = page, PageSize = PageSize, TotalItems = total
        });
    }
    public async Task<IActionResult> Details(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        return product is null ? NotFound() : View(product);
    }
    public IActionResult Contact() => View();
    public IActionResult Error() => View();
}
