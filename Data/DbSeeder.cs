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
        // Tự tạo/cập nhật CSDL theo Migration để bấm Run trong Visual Studio là chạy được ngay
        if (env.IsDevelopment())
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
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
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await SeedSampleProductsAsync(context);
        await SeedSampleCouponsAsync(context);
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
    private static async Task SeedSampleCouponsAsync(ApplicationDbContext context)
    {
        if (await context.Coupons.AnyAsync()) return;
        context.Coupons.AddRange(
            new Coupon { Code = "CHAOBAN", DiscountType = DiscountType.Percent, Value = 15, MaxDiscount = 1_000_000, FirstOrderOnly = true },
            new Coupon { Code = "NAMMOI2027", DiscountType = DiscountType.Percent, Value = 12, MaxDiscount = 800_000, MinOrderTotal = 3_000_000,
                StartDate = new DateTime(2026, 12, 30), EndDate = new DateTime(2027, 1, 31), UsageLimit = 200, OncePerUser = true },
            new Coupon { Code = "NOVA1TR", DiscountType = DiscountType.Amount, Value = 1_000_000, MinOrderTotal = 20_000_000, UsageLimit = 50, OncePerUser = true },
            new Coupon { Code = "GIAM10", DiscountType = DiscountType.Percent, Value = 10, MaxDiscount = 500_000, OncePerUser = true },
            new Coupon { Code = "GIAM200K", DiscountType = DiscountType.Amount, Value = 200_000, MinOrderTotal = 5_000_000, UsageLimit = 100 });
        await context.SaveChangesAsync();
    }
    // Vài sản phẩm mẫu để trang chủ không trống
    private static async Task SeedSampleProductsAsync(ApplicationDbContext context)
    {
        if (await context.Products.IgnoreQueryFilters().AnyAsync()) return;
        // Ảnh mẫu có sẵn trong wwwroot/images/seed: ảnh đầu là ảnh đại diện, còn lại lưu vào ProductImages
        static Product Sample(int categoryId, string name, decimal price, string description, params string[] images) => new()
        {
            CategoryId = categoryId, Name = name, Price = price, Stock = 20, Description = description,
            ImageUrl = $"/images/seed/{images[0]}",
            Images = images.Skip(1).Select(i => new ProductImage { Url = $"/images/seed/{i}" }).ToList()
        };
        context.Products.AddRange(
            Sample(1, "Laptop Dell Inspiron", 15_990_000, "Laptop văn phòng 14 inch", "dell-inspiron.jpg", "dell-inspiron-ban-phim.jpg", "dell-inspiron-touchpad.jpg"),
            Sample(2, "iPhone 16", 22_490_000, "Điện thoại 6.1 inch", "iphone-16.png", "iphone-16-hop.jpg", "iphone-16-camera.jpg"),
            Sample(3, "Tai nghe Bluetooth", 990_000, "Tai nghe không dây", "tai-nghe-1.jpg", "tai-nghe-2.jpg", "tai-nghe-3.jpg"),
            Sample(1, "MacBook Air M2", 24_990_000, "Laptop mỏng nhẹ 13.6 inch, chip Apple M2", "macbook-air-m2.jpg", "macbook-air-m2-nap.jpg"),
            Sample(1, "Lenovo ThinkPad X1 Carbon", 32_990_000, "Laptop doanh nhân 14 inch, vỏ sợi carbon", "thinkpad-x1.jpg", "thinkpad-x1-ban-phim.jpg"),
            Sample(1, "ASUS ROG Zephyrus G14", 42_990_000, "Laptop gaming 14 inch", "rog-zephyrus-g14.jpg", "rog-zephyrus-g14-ban-phim.jpg", "rog-zephyrus-g14-tem.jpg"),
            Sample(2, "Samsung Galaxy S23 Ultra", 23_990_000, "Điện thoại 6.8 inch, 4 camera sau, kèm bút S Pen", "galaxy-s23-ultra.jpg", "galaxy-s23-ultra-lung.jpg", "galaxy-s23-ultra-man-hinh.jpg"),
            Sample(2, "Xiaomi 14", 17_990_000, "Điện thoại 6.36 inch, camera Leica", "xiaomi-14.jpg", "xiaomi-14-man-hinh.jpg"),
            Sample(2, "Xiaomi Redmi Note 10 Pro", 5_490_000, "Điện thoại 6.67 inch, camera 108 MP", "redmi-note-10-pro-lung.jpg", "redmi-note-10-pro-man-hinh.jpg", "redmi-note-10-pro-camera.jpg", "redmi-note-10-pro.jpg"),
            Sample(3, "Chuột Logitech MX Master 3S", 2_290_000, "Chuột không dây cho dân văn phòng", "mx-master-3s.jpg", "mx-master-3s-tren.jpg", "mx-master-3s-canh.jpg"),
            Sample(3, "Tai nghe AirPods Pro 2", 5_690_000, "Tai nghe không dây chống ồn chủ động", "airpods-pro-2.jpg", "airpods-pro-2-tai-nghe.jpg", "airpods-pro-2-hop.jpg"),
            Sample(3, "Bàn phím cơ Mars Gaming MK6", 890_000, "Bàn phím cơ có đèn nền RGB", "ban-phim-mk6.jpg", "ban-phim-mk6-goc.jpg"));
        await context.SaveChangesAsync();
    }
}
