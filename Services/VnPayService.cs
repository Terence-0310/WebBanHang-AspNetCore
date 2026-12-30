using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using WebBanHang.Helpers;
using WebBanHang.Models;
namespace WebBanHang.Services;
// Đọc từ mục "VnPay" (lưu bằng User Secrets, không ghi vào appsettings.json)
public class VnPayOptions
{
    public string TmnCode { get; set; } = string.Empty;      // mã website do VNPay cấp
    public string HashSecret { get; set; } = string.Empty;   // chuỗi bí mật dùng để ký
    public string PayUrl { get; set; } = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
    public bool IsEnabled => !string.IsNullOrWhiteSpace(TmnCode) && !string.IsNullOrWhiteSpace(HashSecret);
}
// Kết quả VNPay gửi về, chỉ được tạo khi chữ ký hợp lệ
public record VnPayResult(string PaymentCode, string TransactionNo, decimal Amount, bool IsSuccess, bool IsCancelled);
// Tạo địa chỉ thanh toán và kiểm tra chữ ký theo tài liệu VNPay 2.1.0
public class VnPayService(VnPayOptions options)
{
    private const int PaymentCodeLength = 12;
    public string CreatePaymentUrl(Order order, string returnUrl, IPAddress? ip)
    {
        var now = DateTime.UtcNow.ToVietnamTime();   // VNPay dùng giờ GMT+7
        // Link thanh toán sống 15 phút nhưng không vượt quá hạn của đơn, để khách không trả tiền cho đơn đã tự hủy
        var expire = now.AddMinutes(15);
        if (order.PaymentDeadline?.ToVietnamTime() is { } deadline && deadline < expire) expire = deadline;
        var data = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = options.TmnCode.Trim(),
            ["vnp_Amount"] = (decimal.Ceiling(order.TotalPrice) * 100).ToString("0", CultureInfo.InvariantCulture),   // VNPay quy định nhân 100
            ["vnp_CurrCode"] = "VND",
            ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_ExpireDate"] = expire.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_IpAddr"] = ip is null || IPAddress.IsLoopback(ip) ? "127.0.0.1" : (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString(),
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = $"Thanh toan don hang {order.Id}",
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = returnUrl,
            // Mã giao dịch không được trùng, nên thêm thời gian để khách thanh toán lại được sau khi thất bại
            ["vnp_TxnRef"] = order.PaymentCode + now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture)
        };
        var query = ToQuery(data);
        return $"{options.PayUrl}?{query}&vnp_SecureHash={Sign(query)}";
    }
    // Trả về null nếu chữ ký sai: dữ liệu đã bị sửa hoặc không phải do VNPay gửi
    public VnPayResult? ReadResult(IQueryCollection query)
    {
        if (!options.IsEnabled) return null;
        var data = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in query)
            if (key.StartsWith("vnp_", StringComparison.Ordinal) && key is not ("vnp_SecureHash" or "vnp_SecureHashType") && !string.IsNullOrEmpty(value))
                data[key] = value.ToString();
        var expected = Encoding.ASCII.GetBytes(Sign(ToQuery(data)));
        var actual = Encoding.ASCII.GetBytes(query["vnp_SecureHash"].ToString().ToLowerInvariant());
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return null;
        string Get(string key) => data.GetValueOrDefault(key, string.Empty);
        var reference = Get("vnp_TxnRef");
        if (Get("vnp_TmnCode") != options.TmnCode.Trim() || reference.Length <= PaymentCodeLength
            || !long.TryParse(Get("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount)) return null;
        return new(reference[..PaymentCodeLength], Get("vnp_TransactionNo"), amount / 100m,
            Get("vnp_ResponseCode") == "00" && Get("vnp_TransactionStatus") == "00", Get("vnp_ResponseCode") == "24");
    }
    private static string ToQuery(SortedDictionary<string, string> data)
        => string.Join('&', data.Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));
    private string Sign(string text)
        => Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(options.HashSecret.Trim()), Encoding.UTF8.GetBytes(text)));
}
