using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Models;
namespace WebBanHang.Repositories;
public class EFCategoryRepository(ApplicationDbContext context) : ICategoryRepository
{
    public async Task<IEnumerable<Category>> GetAllAsync()
        => await context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    public async Task<List<CategoryShowcase>> GetShowcaseAsync()
        => await context.Categories.AsNoTracking()
            .Where(c => c.Products.Any())
            .OrderBy(c => c.Id)
            .Select(c => new CategoryShowcase
            {
                Id = c.Id, Name = c.Name, ProductCount = c.Products.Count(),
                ImageUrl = c.Products.Where(p => p.ImageUrl != null).OrderBy(p => p.Id).Select(p => p.ImageUrl).FirstOrDefault(),
                Featured = c.Products.Where(p => p.ImageUrl != null && p.Stock > 0).OrderByDescending(p => p.Price).FirstOrDefault()
            })
            .ToListAsync();
    public async Task<Category?> GetByIdAsync(int id)
        => await context.Categories.FindAsync(id);
    public async Task AddAsync(Category category)
    {
        context.Categories.Add(category);
        await context.SaveChangesAsync();
    }
    public async Task UpdateAsync(Category category)
    {
        if (context.Entry(category).State == EntityState.Detached)
            context.Categories.Update(category);
        await context.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
    {
        var category = await context.Categories.FindAsync(id);
        if (category is null) return;
        context.Categories.Remove(category);
        await context.SaveChangesAsync();
    }
    public async Task<bool> HasProductsAsync(int id)
        // Tính cả sản phẩm trong thùng rác, vì khóa ngoại vẫn trỏ đến danh mục
        => await context.Products.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == id);
    public async Task<bool> NameExistsAsync(string name, int excludeId = 0)
    {
        var trimmed = name.Trim();
        return await context.Categories.AnyAsync(c => c.Id != excludeId && c.Name == trimmed);
    }
}
