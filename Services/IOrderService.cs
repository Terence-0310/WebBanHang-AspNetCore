using WebBanHang.Models;
namespace WebBanHang.Services;
// Thành công: có OrderId; thất bại: có Error để hiển thị cho khách
public record PlaceOrderResult(int? OrderId, string? Error);
public interface IOrderService
{
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, CheckoutViewModel form, ShoppingCart cart);
    Task<List<Order>> GetByUserAsync(string userId);
    // Có userId: chỉ trả về đơn của đúng người đó
    Task<Order?> GetByIdAsync(int id, string? userId = null);
    Task<(List<Order> Items, int TotalItems)> SearchPagedAsync(string? keyword, OrderStatus? status, int page, int pageSize);
    // Trả về false nếu không được phép chuyển hoặc đơn vừa bị người khác đổi trạng thái
    Task<bool> ChangeStatusAsync(int id, OrderStatus newStatus);
    // Hủy các đơn chuyển khoản đặt trước thời điểm này mà chưa trả đồng nào
    Task CancelExpiredAsync(DateTime before);
    // Khách chỉ được hủy đơn của mình khi đơn còn chờ xác nhận và chưa trả tiền
    Task<bool> CancelByCustomerAsync(int id, string userId);
}
