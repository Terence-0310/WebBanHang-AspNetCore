using System.ComponentModel.DataAnnotations;
using WebBanHang.Models;
namespace WebBanHang.Areas.Admin.Models;
public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public IList<string> Roles { get; set; } = [];
    public bool EmailConfirmed { get; set; }
    public bool IsLocked { get; set; }
    public bool IsCurrentUser { get; set; }
}
public class UserCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(256, ErrorMessage = "Email tối đa 256 ký tự")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự")]
    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = string.Empty;
    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự")]
    [Display(Name = "Địa chỉ")]
    public string? Address { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có từ 6 đến 100 ký tự")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;
    public List<string> AllRoles { get; set; } = [];
    [Display(Name = "Vai trò")]
    public List<string> SelectedRoles { get; set; } = [];
}
public class UserRolesViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public List<string> AllRoles { get; set; } = [];
    public List<string> SelectedRoles { get; set; } = [];
}
public class DashboardViewModel
{
    public int ProductCount { get; set; }
    public int DeletedProductCount { get; set; }
    public int CategoryCount { get; set; }
    public int UserCount { get; set; }
    public int PendingOrderCount { get; set; }
    public decimal Revenue { get; set; }
    public List<Order> RecentOrders { get; set; } = [];
    public List<Product> LowStockProducts { get; set; } = [];
}
