using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Areas.Admin.Models;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Areas.Admin.Controllers;
// Trang tổng quan /Admin – thống kê đơn giản nên dùng DbContext trực tiếp
[Area("Admin")]
[Authorize(Policy = SD.Policy_AdminArea)]
public class HomeController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index() => View(new DashboardViewModel
    {
        ProductCount = await context.Products.CountAsync(),
        DeletedProductCount = await context.Products.IgnoreQueryFilters().CountAsync(p => p.IsDeleted),
        CategoryCount = await context.Categories.CountAsync(),
        UserCount = await context.Users.CountAsync(),
        PendingOrderCount = await context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
        // Doanh thu chỉ tính đơn đã hoàn thành
        Revenue = await context.Orders.Where(o => o.Status == OrderStatus.Completed).SumAsync(o => o.TotalPrice),
        RecentOrders = await context.Orders.AsNoTracking().OrderByDescending(o => o.Id).Take(5).ToListAsync(),
        LowStockProducts = await context.Products.AsNoTracking().Where(p => p.Stock <= SD.LowStock).OrderBy(p => p.Stock).Take(5).ToListAsync()
    });
}
