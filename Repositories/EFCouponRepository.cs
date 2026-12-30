using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Repositories;
public class EFCouponRepository(ApplicationDbContext context) : ICouponRepository
{
    public async Task<List<Coupon>> GetAllAsync()
        => await context.Coupons.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
    public async Task<Coupon?> GetByIdAsync(int id) => await context.Coupons.FindAsync(id);
    public async Task<Coupon?> GetByCodeAsync(string code)
    {
        var normalized = Coupon.Normalize(code);
        return await context.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == normalized);
    }
    public async Task<string?> GetErrorAsync(Coupon coupon, decimal subtotal, string? userId)
        => coupon.GetError(subtotal, DateTime.Now) ?? await GetUserErrorAsync(coupon, userId);
    private async Task<string?> GetUserErrorAsync(Coupon coupon, string? userId)
    {
        if (coupon.UserId is null && !coupon.FirstOrderOnly && !coupon.OncePerUser) return null;
        if (userId is null) return "cần đăng nhập để sử dụng";
        if (coupon.UserId is not null && coupon.UserId != userId) return "chỉ dành cho tài khoản được tặng";
        // Đơn đã hủy không tính, khách được dùng lại mã
        var orders = context.Orders.Where(o => o.UserId == userId && o.Status != OrderStatus.Cancelled);
        if (coupon.FirstOrderOnly && await orders.AnyAsync()) return "chỉ dùng cho đơn hàng đầu tiên";
        if (coupon.OncePerUser && await orders.AnyAsync(o => o.CouponId == coupon.Id)) return "chỉ dùng được một lần cho mỗi tài khoản";
        return null;
    }
    public async Task<List<CouponOffer>> GetOffersAsync(string? userId, decimal? subtotal = null)
    {
        var coupons = await context.Coupons.AsNoTracking()
            .Where(c => c.IsActive && (c.UserId == null ? c.IsPublic : c.UserId == userId))
            .OrderByDescending(c => c.UserId != null).ThenByDescending(c => c.FirstOrderOnly).ThenBy(c => c.Id).ToListAsync();
        var offers = new List<CouponOffer>();
        foreach (var coupon in coupons)
        {
            // Hết hạn, hết lượt, chưa tới ngày: không hiện
            if (coupon.GetError(coupon.MinOrderTotal, DateTime.Now) is not null) continue;
            var error = await GetUserErrorAsync(coupon, userId);
            if (error is not null && userId is not null) continue;   // tài khoản này không còn dùng được
            if (error is not null) offers.Add(new(coupon, "Đăng nhập để dùng mã này"));
            else if (subtotal < coupon.MinOrderTotal) offers.Add(new(coupon, $"Mua thêm {(coupon.MinOrderTotal - subtotal.Value).ToVnd()} để dùng"));
            else offers.Add(new(coupon, null));
        }
        return offers;
    }
    public async Task AddAsync(Coupon coupon)
    {
        context.Coupons.Add(coupon);
        await context.SaveChangesAsync();
    }
    public async Task UpdateAsync(Coupon coupon)
    {
        if (context.Entry(coupon).State == EntityState.Detached)
            context.Coupons.Update(coupon);
        await context.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
        => await context.Coupons.Where(c => c.Id == id).ExecuteDeleteAsync();
    public async Task<bool> CodeExistsAsync(string code, int excludeId = 0)
    {
        var normalized = Coupon.Normalize(code);
        return await context.Coupons.AnyAsync(c => c.Id != excludeId && c.Code == normalized);
    }
}
