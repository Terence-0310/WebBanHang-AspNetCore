namespace WebBanHang.Models;
public enum OrderStatus { Pending, Confirmed, Shipping, Completed, Cancelled }
public static class OrderStatusExtensions
{
    public static string ToLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xác nhận",
        OrderStatus.Confirmed => "Đã xác nhận",
        OrderStatus.Shipping => "Đang giao",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };
    public static string ToBadge(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "bg-warning text-dark",
        OrderStatus.Confirmed => "bg-info text-dark",
        OrderStatus.Shipping => "bg-primary",
        OrderStatus.Completed => "bg-success",
        _ => "bg-secondary"
    };
    // Các trạng thái được phép chuyển tới; đơn đã hoàn thành hoặc đã hủy thì không đổi được nữa
    public static OrderStatus[] NextStatuses(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => [OrderStatus.Confirmed, OrderStatus.Cancelled],
        OrderStatus.Confirmed => [OrderStatus.Shipping, OrderStatus.Cancelled],
        OrderStatus.Shipping => [OrderStatus.Completed, OrderStatus.Cancelled],
        _ => []
    };
}
