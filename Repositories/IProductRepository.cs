using WebBanHang.Models;
namespace WebBanHang.Repositories;
public interface IProductRepository
{
    Task<IEnumerable<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids);
    Task AddAsync(Product product);
    Task UpdateAsync(Product product);
    // Cập nhật có kiểm tra xung đột: ném DbUpdateConcurrencyException nếu dòng đã bị người khác sửa
    Task UpdateAsync(Product product, byte[] originalRowVersion);
    // Xóa mềm (chuyển vào thùng rác)
    Task DeleteAsync(int id);
    Task<IEnumerable<Product>> SearchAsync(string? keyword, int? categoryId);
    Task<(IEnumerable<Product> Items, int TotalItems)> SearchPagedAsync(
        string? keyword, int? categoryId, int page, int pageSize, string? sort = null, string? price = null);
    // Sản phẩm cùng danh mục, dùng ở trang chi tiết
    Task<List<Product>> GetRelatedAsync(Product product, int count);
    // Thùng rác
    Task<IEnumerable<Product>> GetDeletedAsync();
    Task<Product?> GetDeletedByIdAsync(int id);
    Task RestoreAsync(int id);
    Task PermanentDeleteAsync(int id);
}
