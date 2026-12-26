# Nova Store
Tên hiển thị của website là Nova Store; tên dự án, namespace và CSDL vẫn là WebBanHang.

ASP.NET Core MVC (.NET 10) – EF Core 10 với SQL Server, ASP.NET Core Identity, Area Admin.

## Chạy project
1. Cần .NET SDK 10.0.x và SQL Server chạy tại `localhost` (Windows Authentication). Dùng LocalDB thì sửa `Server=` trong `appsettings.json` thành `(localdb)\\MSSQLLocalDB`; dùng SQL Server Express thì sửa thành `.\\SQLEXPRESS`.
2. Cài công cụ EF (một lần trên mỗi máy): `dotnet tool install --global dotnet-ef --version 10.0.16`
3. Tại thư mục dự án:
   ```sh
   dotnet restore
   dotnet ef database update                      # tạo CSDL WebBanHangDb từ 3 migration
   dotnet user-secrets set "Seed:AdminPassword" "Admin@123"
   dotnet run --launch-profile http
   ```
4. Mở http://localhost:5102. Đăng nhập quản trị: `admin@webbanhang.com` / `Admin@123` (chỉ tạo ở môi trường Development).

Có thể mở `BuildAndRun.cmd`: restore, build, cập nhật CSDL rồi chạy profile http.

## Cấu hình tùy chọn (User Secrets, không ghi vào appsettings.json)
| Khóa | Dùng cho |
|---|---|
| `Seed:AdminPassword`, `Seed:AdminEmail` | Tài khoản quản trị mẫu |
| `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret` | Nút "Đăng nhập với Google" (chỉ hiện khi đã đặt) |
| `Smtp:Host`, `Smtp:Port`, `Smtp:UserName`, `Smtp:Password`, `Smtp:FromEmail` | Gửi email xác nhận / quên mật khẩu thật (Gmail: `smtp.gmail.com`, 587, App Password) |

Khi chưa cấu hình `Smtp`, email chỉ được ghi ra log và trang "Xác nhận đăng ký" hiện liên kết xác nhận trực tiếp (chỉ ở Development).
Google: tạo OAuth Client trên Google Cloud Console với Redirect URI `http://localhost:5102/signin-google`.

## EF Core
- Model `Product`, `Category`, `ProductImage` có thuộc tính điều hướng; `Price` là `decimal(18,2)`; Fluent API `DeleteBehavior.Restrict`; `HasData` 3 danh mục.
- `Data/ApplicationDbContext`, chuỗi kết nối SQL Server (`localhost`), migration `InitialCreate`, `AddSoftDeleteAuditConcurrency`, `AddIdentity`.
- `EFProductRepository`, `EFCategoryRepository` (Scoped) thay Mock repository; đã xóa lớp Mock.
- Tìm kiếm theo tên + lọc danh mục + phân trang 8 sản phẩm/trang (`SearchPagedAsync`, `ProductListViewModel`), giữ trạng thái trên URL.
- Tự thực hiện: CRUD danh mục, chặn xóa danh mục còn sản phẩm (kể cả trong thùng rác); nhiều ảnh lưu ở bảng `ProductImages` (thêm/bỏ ảnh khi sửa); xóa file ảnh khi xóa vĩnh viễn hoặc khi thay ảnh; xóa mềm bằng Global Query Filter + trang Thùng rác (khôi phục/xóa vĩnh viễn); `IAuditable` tự ghi `CreatedAt/UpdatedAt` trong `SaveChangesAsync`; `RowVersion` chống ghi đè khi hai người cùng sửa.

## Identity và Area Admin
- `ApplicationUser` (FullName, Address), `IdentityDbContext<ApplicationUser>`, `SD` (hằng vai trò/policy), `DbSeeder` (vai trò Admin, Employee, Customer; admin mẫu; 12 sản phẩm mẫu kèm ảnh trong `wwwroot/images/seed`).
- `_LoginPartial` (Đăng ký/Đăng nhập – Xin chào/Đăng xuất); link "Quản trị" chỉ hiện với Admin.
- Trang Identity đã scaffold và Việt hóa: Login, Register (thêm Họ tên, Địa chỉ, gán vai trò Customer), ExternalLogin, ForgotPassword, RegisterConfirmation, AccessDenied, Lockout. `VietnameseIdentityErrorDescriber` dịch lỗi của Identity.
- Area Admin với `_AdminLayout` (menu dọc: Tổng quan, Sản phẩm, Danh mục, Đơn hàng, Người dùng): quản lý sản phẩm, danh mục, người dùng (thêm, khóa/mở khóa, gán vai trò).
- Trang chủ khách hàng: lưới sản phẩm, lọc danh mục ở menu trên đầu trang, tìm kiếm, phân trang, trang chi tiết.
- Phân quyền theo Policy: `ManageProducts`, `ManageOrders` (Admin, Employee); `DeleteProducts`, `ManageCategories`, `ManageUsers` (chỉ Admin). Nút Xóa/Thùng rác ẩn bằng `IAuthorizationService`.
- `RequireConfirmedAccount = true`; khóa tài khoản sau 5 lần đăng nhập sai.

## Khác biệt có chủ đích
- Chuyển `TargetFramework` từ net11.0 về **net10.0** và `global.json` về SDK 10.0.100 (rollForward) vì giáo trình dùng .NET/EF Core 10 và máy chỉ có SDK 10.0.402.
- Employee cũng vào được Area Admin để quản lý sản phẩm/đơn hàng nhưng không được xóa sản phẩm, không quản lý danh mục, người dùng. Link "Quản trị" chỉ hiện với Admin nên Employee vào bằng địa chỉ `/Admin`.
- Mục "Đơn hàng" trong menu admin và nút "Thêm vào giỏ" đang tắt vì chưa có chức năng giỏ hàng, đơn hàng.
- Xóa sản phẩm = xóa mềm; file ảnh chỉ bị xóa khi "Xóa vĩnh viễn" trong Thùng rác.
- Mật khẩu vẫn theo mặc định của Identity ngoài các thiết lập trong bài: tối thiểu 6 ký tự, cần chữ hoa, chữ thường, chữ số (ví dụ `Abc123`).
- Kiểm tra phía client dùng `wwwroot/js/form-validation.js` (đã thêm email, độ dài tối thiểu, so khớp mật khẩu) thay cho jQuery Validation.
- Gói `Microsoft.VisualStudio.Web.CodeGeneration.Design` (cho Scaffolding) kéo theo NuGet.Packaging 6.12.1 có cảnh báo bảo mật mức thấp NU1901; chỉ dùng lúc thiết kế.

## Nguồn ảnh sản phẩm
Ảnh lấy từ Wikimedia Commons, đã thu nhỏ; ảnh cận cảnh của Dell, ROG và AirPods được cắt từ ảnh gốc:
- Laptop: "Dell Inspiron 7472" – Kskhh, CC BY-SA 4.0.
- iPhone 16: "IPhone 16 Ultramarine Rear" – Padgriffin, CC BY 4.0; "IPhone 16 packaging" – Olgierd Rudak, CC0; "Front camera of iPhone 16" – Kyu3a, CC BY-SA 4.0.
- Tai nghe: "Sony WH-1000XM3" (3 ảnh) – www.digitalpush.net, CC BY 4.0.
- MacBook Air M2: "M2 Macbook Air Midnight model" (2 ảnh) – KKPCW (Kyu3), CC BY-SA 4.0.
- ThinkPad X1 Carbon: "ThinkPad X1 Carbon gen7 (2)" – IAEA Imagebank, CC BY 2.0; "ThinkPad X1 Carbon gen5" – Tinh tế Photo, CC0.
- ASUS ROG: "ASUS ROG Zephyrus 2026-08-15 G14" – P1898, CC BY 4.0.
- Galaxy S23 Ultra: "Samsung Galaxy S23 Ultra (512 GB; 12 GiB RAM) Phantom Black" (3 ảnh) – PantheraLeo1359531, CC BY 4.0.
- Xiaomi 14: "Xiaomi 14", "Xiaomi 14 rear" – 茅野ふたば, CC BY-SA 4.0.
- Redmi Note 10 Pro: "Xiaomi Redmi Note 10 Pro" – Petar Milošević, CC BY-SA 4.0; "Redmi Note 10 Pro" (3 ảnh) – Maksdroider, CC BY-SA 4.0.
- Chuột: "Logitech MX Master 3S" (3 ảnh) – Hayden Schiff, CC BY 4.0.
- AirPods Pro 2: "AirPods Pro (2nd generation)" – Hajoon0102, CC BY-SA 4.0.
- Bàn phím: "Mars Gaming MK6 gaming keyboard" (2 ảnh) – Jorge Franganillo, CC BY 2.0.
