# WebBanHang – Lab 03 + Lab 04
ASP.NET Core MVC (.NET 10) – EF Core 10 với SQL Server, ASP.NET Core Identity, Area Admin.
Nội dung theo `Lab03 - Kết nối dữ liệu với EF Core.docx` và `Lab04 - PhanQuyenUngDung.docx`.

## Chạy project
1. Cần .NET SDK 10.0.x và SQL Server LocalDB (cài kèm Visual Studio). Dùng SQL Server Express thì sửa `Server=` trong `appsettings.json` thành `.\\SQLEXPRESS`.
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

## Bài 3 – EF Core
- Model `Product`, `Category`, `ProductImage` có thuộc tính điều hướng; `Price` là `decimal(18,2)`; Fluent API `DeleteBehavior.Restrict`; `HasData` 3 danh mục.
- `Data/ApplicationDbContext`, chuỗi kết nối LocalDB, migration `InitialCreate`, `AddSoftDeleteAuditConcurrency`, `AddIdentity`.
- `EFProductRepository`, `EFCategoryRepository` (Scoped) thay Mock repository; đã xóa lớp Mock.
- Tìm kiếm theo tên + lọc danh mục + phân trang 8 sản phẩm/trang (`SearchPagedAsync`, `ProductListViewModel`), giữ trạng thái trên URL.
- Tự thực hiện: CRUD danh mục, chặn xóa danh mục còn sản phẩm (kể cả trong thùng rác); nhiều ảnh lưu ở bảng `ProductImages` (thêm/bỏ ảnh khi sửa); xóa file ảnh khi xóa vĩnh viễn hoặc khi thay ảnh; xóa mềm bằng Global Query Filter + trang Thùng rác (khôi phục/xóa vĩnh viễn); `IAuditable` tự ghi `CreatedAt/UpdatedAt` trong `SaveChangesAsync`; `RowVersion` chống ghi đè khi hai người cùng sửa.

## Bài 4 – Identity và Area Admin
- `ApplicationUser` (FullName, Address), `IdentityDbContext<ApplicationUser>`, `SD` (hằng vai trò/policy), `DbSeeder` (vai trò Admin, Employee, Customer; admin mẫu; 3 sản phẩm mẫu).
- `_LoginPartial` (Đăng ký/Đăng nhập – Xin chào/Đăng xuất); link "Quản trị" chỉ hiện với người có quyền vào khu vực quản trị.
- Trang Identity đã scaffold và Việt hóa: Login, Register (thêm Họ tên, Địa chỉ, gán vai trò Customer), ExternalLogin, ForgotPassword, RegisterConfirmation, AccessDenied, Lockout. `VietnameseIdentityErrorDescriber` dịch lỗi của Identity.
- Area Admin với `_AdminLayout` (menu dọc: Tổng quan, Sản phẩm, Danh mục, Đơn hàng, Người dùng): quản lý sản phẩm, danh mục, người dùng (khóa/mở khóa, gán vai trò).
- Trang chủ khách hàng: lưới sản phẩm, lọc danh mục ở sidebar, tìm kiếm, phân trang, trang chi tiết.
- Phân quyền theo Policy: `ManageProducts`, `ManageOrders` (Admin, Employee); `DeleteProducts`, `ManageCategories`, `ManageUsers` (chỉ Admin). Nút Xóa/Thùng rác ẩn bằng `IAuthorizationService`.
- `RequireConfirmedAccount = true` (Yêu cầu 7); khóa tài khoản sau 5 lần đăng nhập sai.

## Khác biệt có chủ đích
- Chuyển `TargetFramework` từ net11.0 về **net10.0** và `global.json` về SDK 10.0.100 (rollForward) vì giáo trình dùng .NET/EF Core 10 và máy chỉ có SDK 10.0.402.
- Employee (Yêu cầu 8) cũng vào được Area Admin để quản lý sản phẩm/đơn hàng nhưng không được xóa sản phẩm, không quản lý danh mục, người dùng. Vì vậy link "Quản trị" hiện với Admin và Employee.
- Mục "Đơn hàng" trong menu admin và nút "Thêm vào giỏ" đang tắt, sẽ dùng ở Bài 5 (giỏ hàng, đơn hàng).
- Xóa sản phẩm = xóa mềm (Yêu cầu 5); file ảnh chỉ bị xóa khi "Xóa vĩnh viễn" trong Thùng rác (Yêu cầu 4).
- Mật khẩu vẫn theo mặc định của Identity ngoài các thiết lập trong bài: tối thiểu 6 ký tự, cần chữ hoa, chữ thường, chữ số (ví dụ `Abc123`).
- Kiểm tra phía client dùng `wwwroot/js/form-validation.js` (đã thêm email, độ dài tối thiểu, so khớp mật khẩu) thay cho jQuery Validation.
- Gói `Microsoft.VisualStudio.Web.CodeGeneration.Design` (cho Scaffolding) kéo theo NuGet.Packaging 6.12.1 có cảnh báo bảo mật mức thấp NU1901; chỉ dùng lúc thiết kế.

## Kiểm thử đã chạy (54/54 đạt)
Đã chạy tự động trên LocalDB: trang chủ/lọc danh mục; chuyển hướng đăng nhập khi vào /Admin; lỗi tiếng Việt ở đăng nhập/đăng ký; thêm sản phẩm kèm 3 ảnh; tìm kiếm + lọc; xung đột RowVersion; bỏ ảnh phụ khi sửa (file bị xóa); CreatedAt/UpdatedAt; chặn xóa danh mục còn sản phẩm, trùng tên danh mục; xóa mềm → ẩn khỏi trang chủ → thùng rác → khôi phục → xóa vĩnh viễn (file ảnh bị xóa); đăng ký → bắt buộc xác nhận email → đăng nhập; email trùng; Customer bị từ chối /Admin (trang 403 tiếng Việt); admin khóa/mở khóa, gán vai trò Employee; Employee không xóa được sản phẩm, không vào Danh mục/Người dùng; admin không tự gỡ quyền Admin; đăng xuất.
Chưa kiểm thử được: đăng nhập Google và gửi email SMTP thật (cần ClientId/Secret và tài khoản SMTP).
