using WebBanHang.Models;
namespace WebBanHang.Repositories;
public interface ICouponRepository
{
    Task<List<Coupon>> GetAllAsync();
    Task<Coupon?> GetByIdAsync(int id);
    Task<Coupon?> GetByCodeAsync(string code);
    // Kiểm tra đủ điều kiện của mã, gồm cả điều kiện theo tài khoản (đơn đầu tiên, mỗi khách một lần, mã tặng riêng)
    Task<string?> GetErrorAsync(Coupon coupon, decimal subtotal, string? userId);
    // Các mã nên hiện cho khách; subtotal khác null thì xét thêm đơn tối thiểu
    Task<List<CouponOffer>> GetOffersAsync(string? userId, decimal? subtotal = null);
    Task AddAsync(Coupon coupon);
    Task UpdateAsync(Coupon coupon);
    Task DeleteAsync(int id);
    Task<bool> CodeExistsAsync(string code, int excludeId = 0);
}
