namespace WebBanHang.Helpers;
// Hằng số dùng chung (Static Details)
public static class SD
{
    public const string Role_Admin = "Admin";
    public const string Role_Customer = "Customer";
    public const string Role_Employee = "Employee";
    public static readonly string[] AllRoles = [Role_Admin, Role_Employee, Role_Customer];

    // Từ mức này trở xuống được xem là sắp hết hàng
    public const int LowStock = 5;
    // Khóa lưu giỏ hàng trong Session
    public const string SessionCart = "Cart";

    // Tên policy phân quyền
    public const string Policy_AdminArea = "AdminArea";           // Admin, Employee: vào khu vực quản trị
    public const string Policy_ManageProducts = "ManageProducts"; // Admin, Employee: thêm/sửa sản phẩm
    public const string Policy_DeleteProducts = "DeleteProducts"; // chỉ Admin: xóa sản phẩm
    public const string Policy_ManageOrders = "ManageOrders";     // Admin, Employee: quản lý đơn hàng
    public const string Policy_ManageCategories = "ManageCategories"; // chỉ Admin
    public const string Policy_ManageCoupons = "ManageCoupons";   // chỉ Admin
    public const string Policy_ManageUsers = "ManageUsers";       // chỉ Admin
}
