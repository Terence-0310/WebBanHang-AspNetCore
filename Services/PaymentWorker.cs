using WebBanHang.Models;
namespace WebBanHang.Services;
// Chạy nền khi có SePay:ApiKey: 10 giây hỏi giao dịch mới một lần, và hủy đơn chuyển khoản quá 24 giờ chưa trả tiền để nhả tồn kho
public class PaymentWorker(IServiceScopeFactory scopes, ILogger<PaymentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                // Chỉ hủy khi vừa kiểm tra được với SePay, để không hủy nhầm đơn đã trả tiền
                if (await scope.ServiceProvider.GetRequiredService<IPaymentService>().SyncAsync(stoppingToken))
                    await scope.ServiceProvider.GetRequiredService<IOrderService>().CancelExpiredAsync(PaymentMethod.BankTransfer, DateTime.UtcNow.AddHours(-24));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Lỗi khi kiểm tra thanh toán");   // lần sau thử lại
            }
        }
    }
}
