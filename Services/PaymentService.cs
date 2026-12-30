using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebBanHang.Data;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Services;
public interface IPaymentService
{
    bool IsWebhookKeyValid(string? authorization);
    // Ghi nhận một khoản tiền vào; trả về false nếu nội dung không khớp đơn hàng nào
    Task<bool> RecordAsync(string transactionId, decimal amount, string? content);
    // Ghi nhận kết quả VNPay (chữ ký đã được kiểm tra); trả về mã đơn và mã phản hồi theo quy định của VNPay
    Task<(int? OrderId, string Code)> RecordVnPayAsync(VnPayResult result);
    // Cửa hàng tự đối chiếu sao kê rồi xác nhận
    Task<bool> ConfirmManuallyAsync(int orderId, string? actor);
    // Hỏi SePay các giao dịch mới; trả về false nếu không hỏi được
    Task<bool> SyncAsync(CancellationToken cancellationToken);
}
public class PaymentService(ApplicationDbContext context, SePayOptions options, HttpClient http, ILogger<PaymentService> logger) : IPaymentService
{
    private const string Prefix = "NOVA";
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // bỏ I, O, 0, 1 vì dễ đọc nhầm
    private const int CodeLength = 12;
    public static string NewCode() => Prefix + RandomNumberGenerator.GetString(Alphabet, CodeLength - Prefix.Length);

    public bool IsWebhookKeyValid(string? authorization)
    {
        // Chưa đặt khóa thì từ chối tất cả, nếu không ai cũng có thể giả báo "đã nhận tiền"
        if (string.IsNullOrWhiteSpace(options.WebhookApiKey) || authorization is null) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(authorization), Encoding.UTF8.GetBytes("Apikey " + options.WebhookApiKey));
    }

    public async Task<bool> RecordAsync(string transactionId, decimal amount, string? content)
    {
        if (string.IsNullOrWhiteSpace(transactionId) || transactionId.Length > 64 || amount <= 0) return false;
        var codes = FindCodes(content);
        if (codes.Count == 0) return false;
        var orderId = await context.Orders.Where(o => o.PaymentCode != null && codes.Contains(o.PaymentCode))
            .Select(o => (int?)o.Id).FirstOrDefaultAsync();
        return orderId is not null && await SaveAsync(transactionId, orderId.Value, amount, content);
    }

    public async Task<(int? OrderId, string Code)> RecordVnPayAsync(VnPayResult result)
    {
        var order = await context.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.PaymentMethod == PaymentMethod.VnPay && o.PaymentCode == result.PaymentCode);
        if (order is null) return (null, "01");                                            // không tìm thấy đơn hàng
        if (result.Amount != decimal.Ceiling(order.TotalPrice)) return (order.Id, "04");   // sai số tiền
        if (!result.IsSuccess) return (order.Id, "00");                                    // đã nhận tin, đơn vẫn chờ thanh toán
        // VNPay báo cùng một giao dịch qua cả ReturnUrl và IPN: chỉ cộng tiền một lần
        var transactionId = $"VNPAY-{result.TransactionNo}";
        if (await context.PaymentTransactions.AnyAsync(t => t.TransactionId == transactionId)) return (order.Id, "02");
        await SaveAsync(transactionId, order.Id, result.Amount, $"VNPay {result.PaymentCode}");
        return (order.Id, "00");
    }

    public async Task<bool> ConfirmManuallyAsync(int orderId, string? actor)
    {
        var order = await context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId);
        return order is { AwaitingPayment: true }
            && await SaveAsync($"MANUAL-{orderId}", orderId, order.TotalPrice - order.PaidAmount, "Cửa hàng xác nhận thủ công", actor);
    }

    public async Task<bool> SyncAsync(CancellationToken cancellationToken)
    {
        // Xét cả đơn vừa hủy: khách có thể đã chuyển tiền ngay trước lúc hủy và cần được hoàn lại
        var recent = DateTime.UtcNow.AddDays(-2);
        var oldest = await context.Orders
            .Where(o => o.PaymentMethod == PaymentMethod.BankTransfer && o.PaidAt == null
                && (o.Status == OrderStatus.Pending || (o.Status == OrderStatus.Cancelled && o.OrderDate > recent)))
            .MinAsync(o => (DateTime?)o.OrderDate, cancellationToken);
        if (oldest is null) return true;
        var since = oldest.Value.AddHours(-1).ToVietnamTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        using var request = new HttpRequestMessage(HttpMethod.Get, options.ApiBase.TrimEnd('/') + "/userapi/transactions/list?limit=100"
            + $"&account_number={Uri.EscapeDataString(options.BankAccount)}&transaction_date_min={Uri.EscapeDataString(since)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            foreach (var item in json.RootElement.GetProperty("transactions").EnumerateArray())
            {
                // SePay trả số tiền dạng chuỗi, ví dụ "250000.00"
                if (decimal.TryParse(item.GetProperty("amount_in").ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
                    await RecordAsync(item.GetProperty("id").ToString(), amount, item.GetProperty("transaction_content").ToString());
            }
            return true;
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException
            || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("Không đọc được giao dịch từ SePay: {Error}", e.Message);
            return false;
        }
    }

    // Ngân hàng hay bỏ dấu cách, dấu gạch và chèn thêm chữ, nên chỉ giữ chữ và số rồi tìm mọi chỗ có thể là mã đơn
    private static List<string> FindCodes(string? content)
    {
        var text = new string((content ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        var codes = new List<string>();
        for (var i = text.IndexOf(Prefix, StringComparison.Ordinal); i >= 0 && i + CodeLength <= text.Length;
             i = text.IndexOf(Prefix, i + 1, StringComparison.Ordinal))
            codes.Add(text.Substring(i, CodeLength));
        return codes;
    }

    private async Task<bool> SaveAsync(string transactionId, int orderId, decimal amount, string? content, string? actor = null)
    {
        if (await context.PaymentTransactions.AnyAsync(t => t.TransactionId == transactionId)) return true;
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            context.PaymentTransactions.Add(new PaymentTransaction
            {
                TransactionId = transactionId, OrderId = orderId, Amount = amount, CreatedAt = DateTime.UtcNow,
                Content = content?.Length > 500 ? content[..500] : content
            });
            context.OrderHistories.Add(new OrderHistory { OrderId = orderId, Action = $"Đã nhận {amount.ToVnd()}", Note = $"Giao dịch {transactionId}", Actor = actor });
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            context.ChangeTracker.Clear();
            return true;   // webhook và lần hỏi định kỳ báo cùng một giao dịch
        }
        // Cộng dồn để khách chuyển thiếu có thể chuyển bù phần còn lại
        await context.Orders.Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.PaidAmount, o => o.PaidAmount + amount));
        await context.Orders.Where(o => o.Id == orderId && o.PaidAt == null && o.PaidAmount >= o.TotalPrice)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.PaidAt, DateTime.UtcNow));
        await transaction.CommitAsync();
        logger.LogInformation("Đơn #{OrderId} nhận {Amount} (giao dịch {TransactionId})", orderId, amount, transactionId);
        return true;
    }
}
