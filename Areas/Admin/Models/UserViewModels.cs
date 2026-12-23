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
}
