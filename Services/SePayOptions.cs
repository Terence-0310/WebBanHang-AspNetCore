namespace WebBanHang.Services;
// Đọc từ mục "SePay" (lưu bằng User Secrets, không ghi vào appsettings.json)
public class SePayOptions
{
    public string BankCode { get; set; } = "MBBank";
    public string BankAccount { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string WebhookApiKey { get; set; } = string.Empty;   // SePay gửi kèm khi gọi webhook
    public string ApiKey { get; set; } = string.Empty;          // dùng để chủ động hỏi SePay, cần khi chạy localhost
    public string ApiBase { get; set; } = "https://my.sepay.vn";
    public bool IsEnabled => !string.IsNullOrWhiteSpace(BankAccount);
    // Ảnh VietQR đã điền sẵn số tiền và nội dung chuyển khoản
    public string QrUrl(decimal amount, string content)
        => "https://qr.sepay.vn/img?template=compact&bank=" + Uri.EscapeDataString(BankCode) + "&acc=" + Uri.EscapeDataString(BankAccount)
           + "&amount=" + decimal.Ceiling(amount).ToString("0") + "&des=" + Uri.EscapeDataString(content);
}
