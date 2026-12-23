using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Data;
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, IHostEnvironment env)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // 1. Tạo các vai trò nếu chưa có
        foreach (var role in SD.AllRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
        // 2. Tài khoản và dữ liệu mẫu: chỉ tạo ở môi trường phát triển,
        //    mật khẩu đọc từ cấu hình bí mật (User Secrets), không ghi trong mã nguồn
        if (!env.IsDevelopment()) return;
        await SeedSampleProductsAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
        var adminEmail = config["Seed:AdminEmail"] ?? "admin@webbanhang.com";
        var adminPassword = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword)) return;
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Quản trị viên"
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, SD.Role_Admin);
        }
    }
    // Vài sản phẩm mẫu (giống dữ liệu giả lập ở Bài 2) để trang chủ không trống
    private static async Task SeedSampleProductsAsync(ApplicationDbContext context)
    {
        if (await context.Products.IgnoreQueryFilters().AnyAsync()) return;
        context.Products.AddRange(
            new Product { Name = "Laptop Dell Inspiron", Price = 15_990_000, Description = "Laptop văn phòng 14 inch", CategoryId = 1 },
            new Product { Name = "iPhone 16", Price = 22_490_000, Description = "Điện thoại 6.1 inch", CategoryId = 2 },
            new Product { Name = "Tai nghe Bluetooth", Price = 990_000, Description = "Tai nghe không dây", CategoryId = 3 });
        await context.SaveChangesAsync();
    }
}
