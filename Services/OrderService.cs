using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Services;
// Nghiệp vụ đặt hàng đụng đến nhiều bảng nên dùng DbContext trực tiếp, không qua repository
public class OrderService(ApplicationDbContext context, ICouponRepository couponRepository) : IOrderService
{
    public async Task<PlaceOrderResult> PlaceOrderAsync(string userId, CheckoutViewModel form, ShoppingCart cart)
    {
        if (cart.Items.Count == 0) return new(null, "Giỏ hàng đang trống");
        var customer = await context.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
        var order = new Order
        {
            UserId = userId, OrderDate = DateTime.UtcNow,
            CustomerName = form.CustomerName.Trim(), PhoneNumber = form.PhoneNumber.Trim(),
            ShippingAddress = form.ShippingAddress.Trim(), Notes = form.Notes?.Trim()
        };
        // Trừ kho và tạo đơn phải cùng thành công hoặc cùng hủy.
        // Thoát khỏi hàm khi chưa Commit thì transaction tự rollback.
        await using var transaction = await context.Database.BeginTransactionAsync();
        // Xóa giỏ trong cùng transaction: bấm đặt hàng hai lần thì yêu cầu sau không còn giỏ để đặt,
        // còn nếu đặt hàng thất bại thì rollback và giỏ vẫn nguyên
        if (await context.UserCarts.Where(c => c.UserId == userId).ExecuteDeleteAsync() == 0)
            return new(null, "Giỏ hàng này đã được đặt. Xem lại trong mục Đơn hàng của tôi");
        // Luôn khóa sản phẩm theo cùng một thứ tự để hai đơn hàng đồng thời không chờ lẫn nhau (deadlock)
        foreach (var item in cart.Items.OrderBy(i => i.ProductId))
        {
            // Kiểm tra và trừ kho trong một câu UPDATE: hai người cùng mua món cuối thì chỉ một người thành công
            var updated = await context.Products
                .Where(p => p.Id == item.ProductId && p.Stock >= item.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - item.Quantity));
            if (updated == 0) return new(null, $"{item.Name} không còn đủ hàng");
            // Giá lấy từ CSDL, không tin giá đang lưu trong giỏ
            var product = await context.Products.AsNoTracking()
                .Where(p => p.Id == item.ProductId)
                .Select(p => new { p.Name, p.Price })
                .FirstAsync();
            if (product.Price != item.Price)
                return new(null, $"{product.Name} vừa đổi giá thành {product.Price.ToVnd()}");
            order.OrderDetails.Add(new OrderDetail
            {
                ProductId = item.ProductId, ProductName = product.Name,
                Price = product.Price, Quantity = item.Quantity
            });
        }
        var subtotal = order.OrderDetails.Sum(d => d.Total);
        if (cart.CouponCode is not null)
        {
            // Giữ một lượt dùng bằng một câu UPDATE để số lượt không vượt giới hạn khi nhiều người đặt cùng lúc
            var used = await context.Coupons
                .Where(c => c.Code == cart.CouponCode && (c.UsageLimit == null || c.UsedCount < c.UsageLimit))
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount + 1));
            if (used == 0) return new(null, $"Mã {cart.CouponCode} đã hết lượt sử dụng");
            var coupon = await context.Coupons.AsNoTracking().FirstAsync(c => c.Code == cart.CouponCode);
            coupon.UsedCount--;   // lượt vừa giữ là của chính đơn này
            if (await couponRepository.GetErrorAsync(coupon, subtotal, userId) is string error)
                return new(null, $"Mã {coupon.Code} {error}");
            order.CouponId = coupon.Id;
            order.CouponCode = coupon.Code;
            order.Discount = coupon.CalculateDiscount(subtotal);
        }
        order.TotalPrice = subtotal - order.Discount;
        // Đơn 0 đồng (giảm hết) không có gì để trả trước nên xử lý như COD
        if (form.PaymentMethod != PaymentMethod.Cod && order.TotalPrice > 0)
        {
            order.PaymentMethod = form.PaymentMethod;
            order.PaymentCode = PaymentService.NewCode();
        }
        if (order.TotalPrice != cart.TotalPrice)
            return new(null, "Ưu đãi vừa thay đổi, vui lòng kiểm tra lại tổng tiền");
        order.Histories.Add(new OrderHistory { Action = "Đặt hàng", Note = order.PaymentMethod.ToLabel(), Actor = customer });
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return new(order.Id, null);
    }
    public async Task<List<Order>> GetByUserAsync(string userId)
        => await context.Orders.Include(o => o.OrderDetails).AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
    public async Task<Order?> GetByIdAsync(int id, string? userId = null)
        => await context.Orders.Include(o => o.OrderDetails).Include(o => o.Histories.OrderByDescending(h => h.Id)).Include(o => o.User).AsSplitQuery().AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && (userId == null || o.UserId == userId));
    public async Task<(List<Order> Items, int TotalItems)> SearchPagedAsync(string? keyword, OrderStatus? status, int page, int pageSize)
    {
        IQueryable<Order> query = context.Orders;
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            var hasId = int.TryParse(key.TrimStart('#'), out var id);
            query = query.Where(o => o.CustomerName.Contains(key) || o.PhoneNumber.Contains(key) || (hasId && o.Id == id));
        }
        if (status is not null)
            query = query.Where(o => o.Status == status);
        var total = await query.CountAsync();
        var items = await query.AsNoTracking().OrderByDescending(o => o.Id)
            .Skip((Math.Max(page, 1) - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        return (items, total);
    }
    public async Task<bool> ChangeStatusAsync(int id, OrderStatus newStatus, string? actor, string? cancelReason = null)
    {
        var current = await context.Orders.Where(o => o.Id == id).Select(o => (OrderStatus?)o.Status).FirstOrDefaultAsync();
        if (current is null || !current.Value.NextStatuses().Contains(newStatus)) return false;
        return await UpdateStatusAsync(id, current.Value, newStatus, actor, cancelReason);
    }
    public async Task<bool> RecordRefundAsync(int id, decimal amount, string? note, string? actor)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        // Bấm hai lần hoặc hai người cùng bấm thì chỉ ghi nhận một lần
        var updated = await context.Orders
            .Where(o => o.Id == id && o.Status == OrderStatus.Cancelled && amount > 0 && o.PaidAmount - o.RefundedAmount == amount)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundedAmount, o => o.PaidAmount));
        if (updated == 0) return false;
        context.OrderHistories.Add(new OrderHistory { OrderId = id, Action = $"Đã hoàn {amount.ToVnd()}", Note = note, Actor = actor });
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }
    public async Task<bool> CancelByCustomerAsync(int id, string userId, string? actor)
        => await context.Orders.AnyAsync(o => o.Id == id && o.UserId == userId)
           && await UpdateStatusAsync(id, OrderStatus.Pending, OrderStatus.Cancelled, actor, "Khách hàng tự hủy", onlyUnpaid: true);
    public async Task CancelExpiredAsync(PaymentMethod method, DateTime before)
    {
        var ids = await context.Orders
            .Where(o => o.PaymentMethod == method && o.Status == OrderStatus.Pending && o.PaidAmount == 0 && o.OrderDate < before)
            .Select(o => o.Id).ToListAsync();
        foreach (var id in ids) await UpdateStatusAsync(id, OrderStatus.Pending, OrderStatus.Cancelled, null, "Quá hạn thanh toán", onlyUnpaid: true);
    }
    private async Task<bool> UpdateStatusAsync(int id, OrderStatus from, OrderStatus to, string? actor, string? cancelReason, bool onlyUnpaid = false)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        // Chỉ đổi khi trạng thái vẫn là "from": bấm hủy hai lần cũng chỉ hoàn kho một lần
        var query = context.Orders.Where(o => o.Id == id && o.Status == from);
        if (onlyUnpaid) query = query.Where(o => o.PaidAmount == 0);
        // Đơn trả trước phải nhận đủ tiền mới được xác nhận
        if (to == OrderStatus.Confirmed) query = query.Where(o => o.PaymentMethod == PaymentMethod.Cod || o.PaidAt != null);
        var updated = await query
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, to));
        if (updated == 0) return false;
        var reason = to == OrderStatus.Cancelled ? cancelReason : null;
        if (reason is not null)
            await context.Orders.Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.CancelReason, reason));
        context.OrderHistories.Add(new OrderHistory { OrderId = id, Action = to.ToLabel(), Note = reason, Actor = actor });
        await context.SaveChangesAsync();
        if (to == OrderStatus.Cancelled)
        {
            var details = await context.OrderDetails.AsNoTracking()
                .Where(d => d.OrderId == id && d.ProductId != null)
                .OrderBy(d => d.ProductId).ToListAsync();
            // Hoàn kho, kể cả sản phẩm đang nằm trong thùng rác
            foreach (var detail in details)
                await context.Products.IgnoreQueryFilters().Where(p => p.Id == detail.ProductId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + detail.Quantity));
            // Trả lại lượt dùng mã giảm giá
            var couponId = await context.Orders.Where(o => o.Id == id).Select(o => o.CouponId).FirstAsync();
            if (couponId is not null)
                await context.Coupons.Where(c => c.Id == couponId && c.UsedCount > 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount - 1));
        }
        if (to == OrderStatus.Completed)
        {
            // Mua xong được tặng mã cho lần sau
            var userId = await context.Orders.Where(o => o.Id == id).Select(o => o.UserId).FirstAsync();
            if (userId is not null)
            {
                context.Coupons.Add(Coupon.CreateReward(userId, id, DateTime.Now));
                await context.SaveChangesAsync();
            }
        }
        await transaction.CommitAsync();
        return true;
    }
}
