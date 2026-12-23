using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Areas.Admin.Models;
using WebBanHang.Data;
using WebBanHang.Helpers;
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
        UserCount = await context.Users.CountAsync()
    });
}
