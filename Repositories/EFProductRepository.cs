using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Models;
namespace WebBanHang.Repositories;
public class EFProductRepository(ApplicationDbContext context) : IProductRepository
{
    public async Task<IEnumerable<Product>> GetAllAsync()
        => await context.Products
            .Include(p => p.Category)   // nạp kèm danh mục (JOIN)
            .AsNoTracking()             // chỉ đọc, không cần theo dõi thay đổi
            .OrderByDescending(p => p.Id)
            .ToListAsync();
    public async Task<Product?> GetByIdAsync(int id)
        => await context.Products
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);
    public async Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids)
        => await context.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync();
    public async Task AddAsync(Product product)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync();
    }
    public async Task UpdateAsync(Product product)
    {
        // Đối tượng lấy từ GetByIdAsync đã được DbContext theo dõi;
        // chỉ gọi Update khi đối tượng chưa được theo dõi.
        if (context.Entry(product).State == EntityState.Detached)
            context.Products.Update(product);
        await context.SaveChangesAsync();
    }
    public async Task UpdateAsync(Product product, byte[] originalRowVersion)
    {
        // So sánh với phiên bản người dùng đã đọc lúc mở form
        context.Entry(product).Property(p => p.RowVersion).OriginalValue = originalRowVersion;
        await UpdateAsync(product);
    }
    public async Task DeleteAsync(int id)
    {
        var product = await context.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return;
        product.IsDeleted = true;   // xóa mềm: chỉ đánh dấu
        await context.SaveChangesAsync();
    }
    public async Task<IEnumerable<Product>> GetDeletedAsync()
        => await context.Products.IgnoreQueryFilters()
            .Include(p => p.Category)
            .Where(p => p.IsDeleted)
            .AsNoTracking()
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync();
    public async Task<Product?> GetDeletedByIdAsync(int id)
        => await context.Products.IgnoreQueryFilters()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsDeleted);
    public async Task RestoreAsync(int id)
    {
        var product = await GetDeletedByIdAsync(id);
        if (product is null) return;
        product.IsDeleted = false;
        await context.SaveChangesAsync();
    }
    public async Task PermanentDeleteAsync(int id)
    {
        var product = await GetDeletedByIdAsync(id);
        if (product is null) return;
        context.Products.Remove(product);   // ProductImages bị xóa theo (cascade)
        await context.SaveChangesAsync();
    }
    public async Task<IEnumerable<Product>> SearchAsync(string? keyword, int? categoryId)
        => await Filter(keyword, categoryId).AsNoTracking().OrderBy(p => p.Name).ToListAsync();
    public async Task<(IEnumerable<Product> Items, int TotalItems)> SearchPagedAsync(
        string? keyword, int? categoryId, int page, int pageSize, string? sort = null, string? price = null)
    {
        var query = Filter(keyword, categoryId);
        if (ProductListViewModel.FindPriceRange(price) is { } range)
            query = query.Where(p => p.Price >= range.Min && (range.Max == null || p.Price < range.Max));
        var total = await query.CountAsync();
        // Luôn xếp thêm theo Id để thứ tự cố định, không bị lặp sản phẩm giữa các trang
        var sorted = sort switch
        {
            "newest" => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
            "price-asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            "price-desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            _ => query.OrderBy(p => p.Name).ThenBy(p => p.Id)
        };
        var items = await sorted.Include(p => p.Images).AsNoTracking()   // kèm ảnh phụ cho thẻ sản phẩm
            .Skip((Math.Max(page, 1) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
    public async Task<List<Product>> GetRelatedAsync(Product product, int count)
        => await context.Products.Include(p => p.Images).AsNoTracking()
            .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderByDescending(p => p.Stock > 0).ThenByDescending(p => p.Id)   // ưu tiên sản phẩm còn hàng
            .Take(count).ToListAsync();
    // Truy vấn IQueryable: chỉ khi gọi ToListAsync/CountAsync mới sinh câu lệnh SQL
    private IQueryable<Product> Filter(string? keyword, int? categoryId)
    {
        IQueryable<Product> query = context.Products.Include(p => p.Category);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            query = query.Where(p => p.Name.Contains(key));   // SQL: LIKE N'%...%'
        }
        if (categoryId is not null)
            query = query.Where(p => p.CategoryId == categoryId);
        return query;
    }
}
