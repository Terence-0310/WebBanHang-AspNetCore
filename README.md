# Nova Store
Tên hiển thị của website là Nova Store; tên dự án, namespace và CSDL vẫn là WebBanHang.

ASP.NET Core MVC (.NET 10) – EF Core 10 với SQL Server, ASP.NET Core Identity, Area Admin.

## Chạy bằng Visual Studio
1. Cần Visual Studio có .NET SDK 10.0.x và SQL Server chạy tại `localhost` (máy dùng LocalDB hoặc SQL Express: xem bước 1 phần dưới).
2. Mở `WebBanHang.sln`, chọn profile **http** cạnh nút Run rồi bấm F5 (hoặc Ctrl+F5). Ở môi trường Development, web tự tạo/cập nhật CSDL và thêm dữ liệu mẫu.
3. Để có tài khoản quản trị trên máy mới: chuột phải vào project → Manage User Secrets, thêm `"Seed:AdminPassword": "Admin@123"` rồi chạy lại.

## Chạy bằng dòng lệnh
1. Cần .NET SDK 10.0.x và SQL Server chạy tại `localhost` (Windows Authentication). Dùng LocalDB thì sửa `Server=` trong `appsettings.json` thành `(localdb)\\MSSQLLocalDB`; dùng SQL Server Express thì sửa thành `.\\SQLEXPRESS`.
2. Cài công cụ EF (một lần trên mỗi máy): `dotnet tool install --global dotnet-ef --version 10.0.16`
3. Tại thư mục dự án:
   ```sh
   dotnet restore
   dotnet ef database update                      # tạo CSDL WebBanHangDb từ 8 migration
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
| `SePay:BankCode`, `SePay:BankAccount`, `SePay:AccountName` | Tài khoản nhận chuyển khoản. Chưa đặt `BankAccount` thì chỉ có COD |
| `SePay:WebhookApiKey` | Khóa SePay gửi kèm khi gọi webhook `/api/payments/sepay` |
| `VnPay:TmnCode`, `VnPay:HashSecret` | Thanh toán VNPay (đăng ký sandbox: https://pay.vnpaytest.vn/dev-registration). Chưa đặt thì không hiện |
| `SePay:ApiKey` | API token của SePay để tự hỏi giao dịch mới; cần khi chạy localhost |

Khi chưa cấu hình `Smtp`, email chỉ được ghi ra log và trang "Xác nhận đăng ký" hiện liên kết xác nhận trực tiếp (chỉ ở Development).
Google: tạo OAuth Client trên Google Cloud Console với Redirect URI `http://localhost:5102/signin-google`.

## EF Core
- Model `Product`, `Category`, `ProductImage` có thuộc tính điều hướng; `Price` là `decimal(18,2)`; Fluent API `DeleteBehavior.Restrict`; `HasData` 3 danh mục.
- `Data/ApplicationDbContext`, chuỗi kết nối SQL Server (`localhost`), migration `InitialCreate`, `AddSoftDeleteAuditConcurrency`, `AddIdentity`, `AddOrdersAndStock`, `AddCouponsAndUserCarts`, `AddOnlinePayment`, `RestrictOrderedProductDelete`, `AddCouponRules`.
- `EFProductRepository`, `EFCategoryRepository` (Scoped) thay Mock repository; đã xóa lớp Mock.
- Tìm kiếm theo tên + lọc danh mục + phân trang 8 sản phẩm/trang (`SearchPagedAsync`, `ProductListViewModel`), giữ trạng thái trên URL.
- Tự thực hiện: CRUD danh mục, chặn xóa danh mục còn sản phẩm (kể cả trong thùng rác); nhiều ảnh lưu ở bảng `ProductImages` (thêm/bỏ ảnh khi sửa); xóa file ảnh khi xóa vĩnh viễn hoặc khi thay ảnh; xóa mềm bằng Global Query Filter + trang Thùng rác (khôi phục/xóa vĩnh viễn); `IAuditable` tự ghi `CreatedAt/UpdatedAt` trong `SaveChangesAsync`; `RowVersion` chống ghi đè khi hai người cùng sửa.

## Identity và Area Admin
- `ApplicationUser` (FullName, Address), `IdentityDbContext<ApplicationUser>`, `SD` (hằng vai trò/policy), `DbSeeder` (vai trò Admin, Employee, Customer; admin mẫu; 12 sản phẩm mẫu kèm ảnh trong `wwwroot/images/seed`).
- `_LoginPartial` (Đăng ký/Đăng nhập – Xin chào/Đăng xuất); link "Quản trị" chỉ hiện với Admin.
- Trang Identity đã scaffold và Việt hóa: Login, Register (thêm Họ tên, Địa chỉ, gán vai trò Customer), ExternalLogin, ForgotPassword, RegisterConfirmation, AccessDenied, Lockout. `VietnameseIdentityErrorDescriber` dịch lỗi của Identity.
- Area Admin với `_AdminLayout` (menu dọc: Tổng quan, Sản phẩm, Danh mục, Đơn hàng, Mã giảm giá, Người dùng): quản lý sản phẩm, danh mục, người dùng (thêm, khóa/mở khóa, gán vai trò).
- Trang chủ khách hàng: lưới sản phẩm, lọc danh mục ở menu trên đầu trang, tìm kiếm, phân trang, trang chi tiết.
- Phân quyền theo Policy: `ManageProducts`, `ManageOrders` (Admin, Employee); `DeleteProducts`, `ManageCategories`, `ManageCoupons`, `ManageUsers` (chỉ Admin). Nút Xóa/Thùng rác ẩn bằng `IAuthorizationService`.
- `RequireConfirmedAccount = true`; khóa tài khoản sau 5 lần đăng nhập sai.

## Giỏ hàng và đặt hàng (Bài 5)
- `CartService` quyết định nơi lưu giỏ (`ShoppingCart`, `CartItem`): khách chưa đăng nhập dùng Session (JSON qua `SessionExtensions`, hết hạn sau 30 phút không thao tác); đã đăng nhập dùng CSDL. Controller và View dùng chung một kiểu giỏ.
- `ShoppingCartController`: thêm, cập nhật số lượng (0 là xóa), xóa, đặt hàng (`[Authorize]`, tự điền họ tên, địa chỉ, số điện thoại từ tài khoản). Form dùng `CheckoutViewModel` nên không nhận giá hay tổng tiền từ trình duyệt.
- `OrderService` dùng `DbContext` trực tiếp. `Order`, `OrderDetail` chép lại tên và giá lúc mua, nên đơn cũ không đổi khi sản phẩm đổi giá.
- Tự thực hiện, yêu cầu 1–7:
  1. Số lượng trong giỏ trên menu (`CartSummaryViewComponent`).
  2. Lịch sử đơn hàng (`/Order`): chỉ xem được đơn của mình, hủy được khi đơn còn chờ xác nhận.
  3. Quản lý đơn hàng (`/Admin/Order`, policy `ManageOrders`): tìm, lọc theo trạng thái, phân trang, chuyển trạng thái Chờ xác nhận → Đã xác nhận → Đang giao → Hoàn thành, hoặc Đã hủy (bắt buộc ghi lý do, khách xem được). Mọi thao tác được ghi vào `OrderHistories`: việc gì, ai làm, lúc nào.
  4. Kiểm tra lại giá: nếu giá đổi sau khi thêm vào giỏ, khách được báo và phải xác nhận lại.
  5. Tồn kho (`Product.Stock`) trừ trong transaction bằng câu `UPDATE ... WHERE Stock >= số lượng`, nên không bán vượt kho khi nhiều người mua cùng lúc; hủy đơn thì hoàn kho.
  6. Mã giảm giá (`/Admin/Coupon`): giảm theo phần trăm (có mức tối đa) hoặc số tiền, đơn tối thiểu, thời hạn, số lượt. Áp dụng ở trang giỏ hàng hoặc trang đặt hàng; điều kiện được kiểm tra lại khi đặt hàng; hủy đơn thì trả lại lượt. Đơn hàng chép lại mã và số tiền đã giảm. Mã mẫu (Development): `CHAOBAN` (đơn đầu tiên), `NAMMOI2027`, `NOVA1TR`, `GIAM10`, `GIAM200K`. Đơn hoàn thành thì khách được tặng một mã `CAMON...` riêng, dùng một lần trong 30 ngày. Khách xem và chọn mã ở `/Coupon`, trang giỏ hàng và trang đặt hàng.
  7. Giỏ hàng trong CSDL (`UserCarts`, `UserCartItems`): mỗi tài khoản một giỏ, còn nguyên khi đổi máy. Khi đăng nhập, giỏ trong Session được cộng vào giỏ của tài khoản. Giỏ bị xóa trong cùng transaction với việc tạo đơn nên gửi form hai lần chỉ tạo một đơn.
  8. Thanh toán trực tuyến bằng mã VietQR qua SePay (`PaymentController`, `PaymentService`):
     - Mỗi đơn có mã riêng `NOVA` + 8 ký tự trong nội dung chuyển khoản. Trang `/Payment/Pay/{id}` hiện mã QR và tự chuyển khi nhận đủ tiền.
     - Tiền được ghi nhận bằng ba cách: SePay gọi webhook (khi web có tên miền công khai), `PaymentWorker` hỏi API SePay 10 giây một lần (khi có `SePay:ApiKey`), hoặc nhân viên bấm "Xác nhận đã nhận tiền".
     - `PaymentTransactions.TransactionId` là duy nhất nên một giao dịch báo nhiều lần chỉ cộng một lần. Chuyển thiếu thì trang hiện mã QR cho phần còn lại.
     - Chưa nhận đủ tiền thì không chuyển được sang "Đã xác nhận". Đơn đã trả tiền mà bị hủy hiện "Cần hoàn tiền"; cửa hàng tự chuyển trả rồi bấm "Đã hoàn tiền" để ghi nhận.
     - Đơn chuyển khoản chưa trả tiền sau 24 giờ tự hủy và nhả tồn kho (chỉ khi có `SePay:ApiKey` và vừa kiểm tra được với SePay).
  9. Thanh toán VNPay sandbox (`VnPayService`, `PaymentController`): ký và kiểm tra HMAC-SHA512, sai chữ ký hoặc sai số tiền thì không cập nhật đơn. Kết quả nhận qua `/Payment/VnPayReturn` (khách quay về) và IPN `/api/payments/vnpay` (khi web có tên miền công khai); một giao dịch chỉ ghi nhận một lần. Thanh toán thất bại hoặc bị hủy thì đơn vẫn chờ, bấm "Thanh toán ngay" để trả lại. Đơn chưa trả tiền sau 2 giờ (`Order.VnPayTimeLimit`) được `ExpiredOrderWorker` tự hủy, hoàn kho và trả lại lượt mã giảm giá.
     Thẻ thử: NCB `9704198526191432198`, NGUYEN VAN A, phát hành 07/15, OTP 123456.
- Migration gán tồn kho 20 cho các sản phẩm đã có.

## Giao diện và hiệu ứng

- Trang chủ: banner, phiếu giảm giá, hàng mới và ô danh mục lấy từ CSDL, lọc theo khoảng giá, sắp xếp, gợi ý khi gõ tìm kiếm (`Home/Suggest`).
- Trang chi tiết: chọn số lượng, "Thêm vào giỏ", "Mua ngay" (chuyển thẳng đến đặt hàng), sản phẩm cùng danh mục.
- `wwwroot/js/site.js`: thêm vào giỏ và cập nhật giỏ không tải lại trang, thông báo nổi, hộp xác nhận, hiện dần khi cuộn. Tắt JavaScript thì các form vẫn gửi như bình thường.
- `wwwroot/css/site-theme.css`: màu chủ đạo là các biến ở `:root`. Hiệu ứng tự tắt khi hệ điều hành bật chế độ giảm chuyển động.
- Trang lỗi 400/404: `Views/Home/StatusPage.cshtml`, gọi qua `UseStatusCodePagesWithReExecute`.
- Phông chữ Be Vietnam Pro (giấy phép OFL) đặt sẵn trong `wwwroot/fonts`, không cần tải từ mạng.

## Khác biệt có chủ đích
- Sản phẩm đã có trong đơn hàng không xóa vĩnh viễn được, chỉ ẩn trong Thùng rác. Xóa tài khoản không xóa đơn hàng: `UserId` trong đơn chuyển thành NULL.
- Thời gian của đơn hàng và thanh toán lưu theo UTC, hiển thị theo giờ Việt Nam.
- Chuyển `TargetFramework` từ net11.0 về **net10.0** và `global.json` về SDK 10.0.100 (rollForward) vì giáo trình dùng .NET/EF Core 10 và máy chỉ có SDK 10.0.402.
- Employee cũng vào được Area Admin để quản lý sản phẩm/đơn hàng nhưng không được xóa sản phẩm, không quản lý danh mục, người dùng. Link "Quản trị" chỉ hiện với Admin nên Employee vào bằng địa chỉ `/Admin`.
- Xóa sản phẩm = xóa mềm; file ảnh chỉ bị xóa khi "Xóa vĩnh viễn" trong Thùng rác.
- Mật khẩu vẫn theo mặc định của Identity ngoài các thiết lập trong bài: tối thiểu 6 ký tự, cần chữ hoa, chữ thường, chữ số (ví dụ `Abc123`).
- Kiểm tra phía client dùng `wwwroot/js/form-validation.js` (đã thêm email, độ dài tối thiểu, so khớp mật khẩu) thay cho jQuery Validation.
- Gói `Microsoft.VisualStudio.Web.CodeGeneration.Design` (cho Scaffolding) kéo theo NuGet.Packaging 6.12.1 có cảnh báo bảo mật mức thấp NU1901; chỉ dùng lúc thiết kế.

## Nguồn ảnh sản phẩm
Ảnh lấy từ Wikimedia Commons, đã thu nhỏ; ảnh cận cảnh của Dell, ROG, AirPods và ảnh kẹp điện thoại, đế sạc Anker được cắt từ ảnh gốc:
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
- MacBook Pro 14: "MacBook Pro (14-inch, M5, Space Black)" – AzureSaturn, CC0.
- Surface Laptop Studio: "Surface Laptop Studio - 1", "- 2", "- 3" – KKPCW, CC BY-SA 4.0.
- Google Pixel 8: "Google Pixel 8 Rose" (3 ảnh) – IXTA9839, CC BY-SA 4.0.
- Kẹp điện thoại: "Smartphone tripod braces" – Draco flavus, CC BY-SA 3.0.
- Cáp USB-C: "Cavo USB-C = USB-C della Samsung" – ItzANormalFioko, CC BY-SA 3.0.
- Thẻ nhớ: "SanDisk Ultra microSDHC card, 32GB" – Paowee, CC BY-SA 4.0; "SanDisk Ultra 32GB MicroSD card with Adapter - 2015" – Choe Kwangmo, CC0.
- Củ sạc: "Silicon vs GaN 30W USB-C chargers" – 4300streetcar, CC BY 4.0.
- Sạc dự phòng: "MiPowerBankPro10000mAhQC30Xiaomi" (2 ảnh) – OnionBulb, CC BY-SA 4.0.
- Đế sạc Anker: "Wireless Charging Pad 2018", "Wireless Charging Pad" – Seawhelan, CC BY-SA 4.0.
- Sạc MagSafe: "MagSafe and USB-C Cable Charger for iPhone" – James Tamim, CC BY-SA 4.0; "MagSafe (iPhone)" – Trending Reviews, CC BY 3.0.
- Ốp lưng: "Apple iPhone 17 Silicone Case (Black)" (3 ảnh) – 茅野ふたば, CC BY-SA 4.0.
- Loa JBL: "JBL GO2 Bluetooth speaker" (3 ảnh) – Pittigrilli, CC BY-SA 4.0.
- Apple Watch: "Apple Watch Series 8" – iGeeksBlog, CC BY-SA 4.0.
- Galaxy Buds+: "SAMSUNG Galaxy Buds+" (3 ảnh) – Dinkun Chen, CC BY-SA 4.0.
