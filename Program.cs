//  ChatGPT: hỏi đáp để hiểu và giải thích từng phần code của bài:
//    https://chatgpt.com/share/6b2b48ec-cf80-83ec-a8a9-411679310e1b
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Middleware;
using WebBanHang.Models;
using WebBanHang.Repositories;
using WebBanHang.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký DbContext với SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
        // MARS (trong chuỗi kết nối) không hỗ trợ savepoint; đặt hàng luôn rollback toàn bộ nên không cần đến
        .ConfigureWarnings(w => w.Ignore(SqlServerEventId.SavepointsDisabledBecauseOfMARS)));

// ASP.NET Core Identity: quản lý người dùng và vai trò, lưu trữ bằng EF Core
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        // Bắt buộc xác nhận email trước khi đăng nhập
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>()   // Việt hóa lỗi của Identity
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Kiểm tra lại cookie mỗi phút: tài khoản bị khóa/đổi vai trò sẽ sớm bị đăng xuất
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// Đăng nhập Google: chỉ bật khi đã lưu ClientId/ClientSecret bằng User Secrets
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication().AddGoogle(o =>
    {
        o.ClientId = googleClientId;
        o.ClientSecret = googleClientSecret;
    });
}

// Gửi email: SMTP thật nếu đã cấu hình mục "Smtp", ngược lại chỉ ghi log
var smtp = builder.Configuration.GetSection("Smtp").Get<SmtpOptions>();
if (!string.IsNullOrWhiteSpace(smtp?.Host))
{
    builder.Services.AddSingleton(smtp);
    builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddTransient<IEmailSender, LoggingEmailSender>();
}

// Thanh toán chuyển khoản: chỉ hiện khi đã đặt SePay:BankAccount
var sePay = builder.Configuration.GetSection("SePay").Get<SePayOptions>() ?? new SePayOptions();
builder.Services.AddSingleton(sePay);
builder.Services.AddHttpClient<IPaymentService, PaymentService>(client => client.Timeout = TimeSpan.FromSeconds(8));
// SePay không gọi webhook vào localhost được, nên khi có ApiKey thì chủ động hỏi SePay
if (sePay.IsEnabled && !string.IsNullOrWhiteSpace(sePay.ApiKey))
    builder.Services.AddHostedService<PaymentWorker>();

// VNPay: chỉ hiện khi đã đặt VnPay:TmnCode và VnPay:HashSecret
builder.Services.AddSingleton(builder.Configuration.GetSection("VnPay").Get<VnPayOptions>() ?? new VnPayOptions());
builder.Services.AddSingleton<VnPayService>();
builder.Services.AddHostedService<ExpiredOrderWorker>();   // đơn VNPay quá hạn chưa trả tiền thì tự hủy

// Phân quyền theo Policy thay vì ghi cứng tên vai trò
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(SD.Policy_AdminArea, p => p.RequireRole(SD.Role_Admin, SD.Role_Employee));
    options.AddPolicy(SD.Policy_ManageProducts, p => p.RequireRole(SD.Role_Admin, SD.Role_Employee));
    options.AddPolicy(SD.Policy_DeleteProducts, p => p.RequireRole(SD.Role_Admin));
    options.AddPolicy(SD.Policy_ManageOrders, p => p.RequireRole(SD.Role_Admin, SD.Role_Employee));
    options.AddPolicy(SD.Policy_ManageCategories, p => p.RequireRole(SD.Role_Admin));
    options.AddPolicy(SD.Policy_ManageCoupons, p => p.RequireRole(SD.Role_Admin));
    options.AddPolicy(SD.Policy_ManageUsers, p => p.RequireRole(SD.Role_Admin));
});

builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((value, name) => $"Giá trị '{value}' không hợp lệ cho {name}");
    messages.SetValueMustBeANumberAccessor(name => $"{name} phải là số");
    messages.SetValueMustNotBeNullAccessor(name => "Vui lòng nhập giá trị");
});
// Session lưu giỏ hàng của khách chưa đăng nhập: dữ liệu nằm trong bộ nhớ máy chủ, trình duyệt chỉ giữ cookie chứa mã phiên
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;      // JavaScript không đọc được cookie
    options.Cookie.IsEssential = true;
});
builder.Services.AddRazorPages();   // giao diện Identity được xây dựng bằng Razor Pages

builder.Services.AddScoped<IProductRepository, EFProductRepository>();
builder.Services.AddScoped<ICategoryRepository, EFCategoryRepository>();
builder.Services.AddScoped<ICouponRepository, EFCouponRepository>();
builder.Services.AddScoped<IImageStorage, LocalImageStorage>();
builder.Services.AddHttpContextAccessor();   // CartService cần biết người dùng và Session hiện tại
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

app.UseMiddleware<RequestTimingMiddleware>();
// Dùng định dạng số en-US (dấu chấm thập phân) để việc kiểm tra dữ liệu không bị lỗi
app.UseRequestLocalization("en-US");

// Tạo vai trò và tài khoản quản trị mặc định
await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Environment);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// Lỗi không có nội dung (404, 400...) được thay bằng trang thông báo, mã trạng thái giữ nguyên
app.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();          // phải đứng trước các endpoint dùng HttpContext.Session
app.UseAuthentication();   // xác thực: xác định người dùng là ai
app.UseAuthorization();    // phân quyền: kiểm tra người dùng được phép làm gì
app.MapStaticAssets();

// Route cho Area phải khai báo trước route mặc định
app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
// Không gắn WithStaticAssets: bản nén CSS/JS tạo lúc khởi động sẽ bị rỗng nếu sửa file khi web đang chạy
app.MapRazorPages();

app.Run();
