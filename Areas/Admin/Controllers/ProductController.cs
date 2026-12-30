using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
using WebBanHang.Services;
namespace WebBanHang.Areas.Admin.Controllers;
[Area("Admin")]
[Authorize(Policy = SD.Policy_ManageProducts)]   // Admin, Employee
public class ProductController(IProductRepository productRepository,
    ICategoryRepository categoryRepository, IImageStorage imageStorage) : Controller
{
    private const int PageSize = 8;
    // GET: /Admin/Product?keyword=...&categoryId=...&page=...
    public async Task<IActionResult> Index(string? keyword, int? categoryId, int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await productRepository.SearchPagedAsync(keyword, categoryId, page, PageSize);
        await LoadCategoriesAsync(categoryId);
        return View(new ProductListViewModel
        {
            Products = items, Keyword = keyword, CategoryId = categoryId,
            CurrentPage = page, PageSize = PageSize, TotalItems = total
        });
    }
    public async Task<IActionResult> Display(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        return product is null ? NotFound() : View(product);
    }
    public async Task<IActionResult> Add()
    {
        await LoadCategoriesAsync();
        return View(new ProductFormViewModel());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(ProductFormViewModel model)
    {
        await ValidateFormAsync(model);
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(model.CategoryId);
            return View(model);
        }
        var product = new Product
        {
            Name = model.Name.Trim(), Price = model.Price, Stock = model.Stock,
            Description = model.Description, CategoryId = model.CategoryId
        };
        if (model.ImageFile is not null)
            product.ImageUrl = await imageStorage.SaveAsync(model.ImageFile);
        // Mỗi ảnh phụ là một dòng trong bảng ProductImages; EF Core tự lưu các dòng con
        foreach (var file in model.ImageFiles)
            product.Images.Add(new ProductImage { Url = await imageStorage.SaveAsync(file) });
        await productRepository.AddAsync(product);
        TempData["Message"] = $"Đã thêm sản phẩm {product.Name}";
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Update(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        if (product is null) return NotFound();
        await LoadCategoriesAsync(product.CategoryId);
        return View(ToForm(product));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, ProductFormViewModel model)
    {
        if (id != model.Id) return NotFound();
        var existing = await productRepository.GetByIdAsync(id);
        if (existing is null) return NotFound();
        await ValidateFormAsync(model);
        if (!ModelState.IsValid)
        {
            model.ImageUrl = existing.ImageUrl;
            model.ExistingImages = existing.Images.ToList();
            await LoadCategoriesAsync(model.CategoryId);
            return View(model);
        }
        var filesToDelete = new List<string?>();
        var newFiles = new List<string>();
        existing.Name = model.Name.Trim();
        existing.Price = model.Price;
        existing.Stock = model.Stock;
        existing.Description = model.Description;
        existing.CategoryId = model.CategoryId;
        if (model.ImageFile is not null)
        {
            filesToDelete.Add(existing.ImageUrl);
            existing.ImageUrl = await imageStorage.SaveAsync(model.ImageFile);
            newFiles.Add(existing.ImageUrl);
        }
        foreach (var image in existing.Images.Where(i => model.RemoveImageIds.Contains(i.Id)).ToList())
        {
            filesToDelete.Add(image.Url);
            existing.Images.Remove(image);
        }
        foreach (var file in model.ImageFiles)
        {
            var url = await imageStorage.SaveAsync(file);
            newFiles.Add(url);
            existing.Images.Add(new ProductImage { Url = url });
        }
        try
        {
            await productRepository.UpdateAsync(existing, model.RowVersion);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Người khác đã lưu trước: không ghi đè, bỏ các file vừa upload
            newFiles.ForEach(imageStorage.Delete);
            ModelState.AddModelError(string.Empty, "Dữ liệu đã bị người khác thay đổi. Vui lòng tải lại trang.");
            var current = await productRepository.GetByIdAsync(id);
            model.ImageUrl = current?.ImageUrl;
            model.ExistingImages = current?.Images.ToList() ?? [];
            await LoadCategoriesAsync(model.CategoryId);
            return View(model);
        }
        // Chỉ xóa file cũ sau khi đã lưu cơ sở dữ liệu thành công
        filesToDelete.ForEach(imageStorage.Delete);
        TempData["Message"] = "Đã cập nhật sản phẩm";
        return RedirectToAction(nameof(Index));
    }
    [Authorize(Policy = SD.Policy_DeleteProducts)]   // chỉ Admin được xóa
    public async Task<IActionResult> Delete(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        return product is null ? NotFound() : View(product);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Policy = SD.Policy_DeleteProducts)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await productRepository.GetByIdAsync(id) is null) return NotFound();
        await productRepository.DeleteAsync(id);   // xóa mềm
        TempData["Message"] = "Đã chuyển sản phẩm vào thùng rác";
        return RedirectToAction(nameof(Index));
    }
    // GET: /Admin/Product/Trash – danh sách sản phẩm đã xóa mềm
    [Authorize(Policy = SD.Policy_DeleteProducts)]
    public async Task<IActionResult> Trash() => View(await productRepository.GetDeletedAsync());
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = SD.Policy_DeleteProducts)]
    public async Task<IActionResult> Restore(int id)
    {
        if (await productRepository.GetDeletedByIdAsync(id) is null) return NotFound();
        await productRepository.RestoreAsync(id);
        TempData["Message"] = "Đã khôi phục sản phẩm";
        return RedirectToAction(nameof(Trash));
    }
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = SD.Policy_DeleteProducts)]
    public async Task<IActionResult> PermanentDelete(int id)
    {
        var product = await productRepository.GetDeletedByIdAsync(id);
        if (product is null) return NotFound();
        var urls = product.Images.Select(i => i.Url).Prepend(product.ImageUrl).ToList();
        try
        {
            await productRepository.PermanentDeleteAsync(id);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 })   // 547: vi phạm khóa ngoại
        {
            TempData["Error"] = $"Không thể xóa vĩnh viễn {product.Name} vì đã có trong đơn hàng. Sản phẩm vẫn được ẩn trong thùng rác.";
            return RedirectToAction(nameof(Trash));
        }
        // Xóa file ảnh đại diện và các ảnh phụ trong wwwroot/images
        urls.ForEach(imageStorage.Delete);
        TempData["Message"] = $"Đã xóa vĩnh viễn {product.Name}";
        return RedirectToAction(nameof(Trash));
    }
    private static ProductFormViewModel ToForm(Product product) => new()
    {
        Id = product.Id, Name = product.Name, Price = product.Price, Stock = product.Stock,
        Description = product.Description, CategoryId = product.CategoryId,
        ImageUrl = product.ImageUrl, ExistingImages = product.Images.ToList(),
        RowVersion = product.RowVersion
    };
    private async Task ValidateFormAsync(ProductFormViewModel model)
    {
        if (await categoryRepository.GetByIdAsync(model.CategoryId) is null)
            ModelState.AddModelError(nameof(model.CategoryId), "Danh mục không tồn tại");
        // Attribute kiểm tra đuôi và dung lượng; service kiểm tra thêm chữ ký file.
        if (ModelState.GetFieldValidationState(nameof(model.ImageFile)) != ModelValidationState.Invalid)
            ValidateImage(model.ImageFile, nameof(model.ImageFile));
        if (ModelState.GetFieldValidationState(nameof(model.ImageFiles)) != ModelValidationState.Invalid)
            foreach (var file in model.ImageFiles) ValidateImage(file, nameof(model.ImageFiles));
    }
    private void ValidateImage(IFormFile? file, string field)
    {
        if (file is not null && !imageStorage.IsValid(file, out var error))
            ModelState.AddModelError(field, error);
    }
    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        ViewBag.Categories = new SelectList(await categoryRepository.GetAllAsync(), "Id", "Name", selectedId);
    }
}
