using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Areas.Admin.Controllers;
[Area("Admin")]
[Authorize(Policy = SD.Policy_ManageCategories)]   // chỉ Admin
public class CategoryController(ICategoryRepository categoryRepository) : Controller
{
    public async Task<IActionResult> Index() => View(await categoryRepository.GetAllAsync());
    public IActionResult Add() => View(new Category());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(Category category)
    {
        await ValidateNameAsync(category, 0);
        if (!ModelState.IsValid) return View(category);
        category.Name = category.Name.Trim();
        await categoryRepository.AddAsync(category);
        TempData["Message"] = "Đã thêm danh mục";
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Update(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        return category is null ? NotFound() : View(category);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, Category model)
    {
        if (id != model.Id) return NotFound();
        var existing = await categoryRepository.GetByIdAsync(id);
        if (existing is null) return NotFound();
        await ValidateNameAsync(model, id);
        if (!ModelState.IsValid) return View(model);
        existing.Name = model.Name.Trim();   // đối tượng đang được theo dõi: chỉ cần gán rồi lưu
        await categoryRepository.UpdateAsync(existing);
        TempData["Message"] = "Đã cập nhật danh mục";
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Delete(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        return category is null ? NotFound() : View(category);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        if (category is null) return NotFound();
        // Kiểm tra trước khi xóa; quan hệ cũng cấu hình DeleteBehavior.Restrict ở SQL Server
        if (await categoryRepository.HasProductsAsync(id))
        {
            ModelState.AddModelError(string.Empty, "Không thể xóa danh mục đang có sản phẩm");
            return View("Delete", category);
        }
        await categoryRepository.DeleteAsync(id);
        TempData["Message"] = "Đã xóa danh mục";
        return RedirectToAction(nameof(Index));
    }
    private async Task ValidateNameAsync(Category category, int id)
    {
        if (!string.IsNullOrWhiteSpace(category.Name) && await categoryRepository.NameExistsAsync(category.Name, id))
            ModelState.AddModelError(nameof(category.Name), "Tên danh mục đã tồn tại");
    }
}
