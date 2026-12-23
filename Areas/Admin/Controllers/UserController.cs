using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Areas.Admin.Models;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Areas.Admin.Controllers;
[Area("Admin")]
[Authorize(Policy = SD.Policy_ManageUsers)]   // chỉ Admin
public class UserController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    // GET: /Admin/User?keyword=...
    public async Task<IActionResult> Index(string? keyword)
    {
        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            query = query.Where(u => u.Email!.Contains(key) || (u.FullName != null && u.FullName.Contains(key)));
        }
        var users = await query.OrderBy(u => u.Email).ToListAsync();
        var currentId = userManager.GetUserId(User);
        var model = new List<UserListItemViewModel>();
        foreach (var user in users)
        {
            model.Add(new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                FullName = user.FullName,
                Roles = await userManager.GetRolesAsync(user),
                EmailConfirmed = user.EmailConfirmed,
                IsLocked = user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.UtcNow,
                IsCurrentUser = user.Id == currentId
            });
        }
        ViewBag.Keyword = keyword;
        return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập";
            return RedirectToAction(nameof(Index));
        }
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        await userManager.UpdateSecurityStampAsync(user);   // buộc đăng xuất ở lần kiểm tra cookie kế tiếp
        TempData["Message"] = $"Đã khóa tài khoản {user.Email}";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unlock(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        TempData["Message"] = $"Đã mở khóa tài khoản {user.Email}";
        return RedirectToAction(nameof(Index));
    }
    // GET: /Admin/User/Roles/{id}
    public async Task<IActionResult> Roles(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View(new UserRolesViewModel
        {
            Id = user.Id, Email = user.Email ?? string.Empty, FullName = user.FullName,
            AllRoles = await AllRolesAsync(),
            SelectedRoles = (await userManager.GetRolesAsync(user)).ToList()
        });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Roles(string id, List<string> selectedRoles)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var allRoles = await AllRolesAsync();
        selectedRoles = selectedRoles.Where(allRoles.Contains).ToList();
        var current = await userManager.GetRolesAsync(user);
        if (user.Id == userManager.GetUserId(User) && current.Contains(SD.Role_Admin) && !selectedRoles.Contains(SD.Role_Admin))
        {
            ModelState.AddModelError(string.Empty, "Không thể tự gỡ vai trò Admin của tài khoản đang đăng nhập");
            return View(new UserRolesViewModel
            {
                Id = user.Id, Email = user.Email ?? string.Empty, FullName = user.FullName,
                AllRoles = allRoles, SelectedRoles = selectedRoles
            });
        }
        var toAdd = selectedRoles.Except(current).ToList();
        var toRemove = current.Except(selectedRoles).ToList();
        if (toAdd.Count > 0) await userManager.AddToRolesAsync(user, toAdd);
        if (toRemove.Count > 0) await userManager.RemoveFromRolesAsync(user, toRemove);
        await userManager.UpdateSecurityStampAsync(user);   // vai trò mới có hiệu lực sau khi cookie được làm mới
        if (user.Id == userManager.GetUserId(User))
            await signInManager.RefreshSignInAsync(user);   // tự sửa vai trò của mình: cấp lại cookie ngay
        TempData["Message"] = $"Đã cập nhật vai trò cho {user.Email}";
        return RedirectToAction(nameof(Index));
    }
    private async Task<List<string>> AllRolesAsync()
        => await roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
}
