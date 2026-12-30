using WebBanHang.Models;
namespace WebBanHang.Services;
// Chạy nền mỗi phút: hủy đơn VNPay quá hạn chưa thanh toán để trả lại tồn kho và mã giảm giá
public class ExpiredOrderWorker(IServiceScopeFactory scopes, ILogger<ExpiredOrderWorker> logger) : BackgroundService
{
    // Khách trả tiền sát giờ thì kết quả của VNPay về trễ một chút, nên đợi thêm rồi mới hủy
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IOrderService>()
                    .CancelExpiredAsync(PaymentMethod.VnPay, DateTime.UtcNow - Order.VnPayTimeLimit - Grace);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Lỗi khi hủy đơn quá hạn thanh toán");   // lần sau thử lại
            }
        }
    }
}
