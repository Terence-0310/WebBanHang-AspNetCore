using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;
namespace WebBanHang.Services;
// Cấu hình đọc từ mục "Smtp" (lưu bằng User Secrets, không ghi vào appsettings.json)
public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;   // Gmail: App Password 16 ký tự
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "Nova Store";
}
// Gửi email thật qua SMTP bằng MailKit (ví dụ smtp.gmail.com:587)
public class SmtpEmailSender(SmtpOptions options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(options.FromName,
            string.IsNullOrWhiteSpace(options.FromEmail) ? options.UserName : options.FromEmail));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlMessage }.ToMessageBody();
        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(options.Host, options.Port,
            // 465: mã hóa ngay từ đầu; 587: bắt buộc nâng cấp lên TLS; cổng khác (máy chủ mail thử nghiệm) thì tùy máy chủ
            options.Port switch { 465 => SecureSocketOptions.SslOnConnect, 587 => SecureSocketOptions.StartTls, _ => SecureSocketOptions.StartTlsWhenAvailable });
        if (!string.IsNullOrEmpty(options.UserName))
            await client.AuthenticateAsync(options.UserName, options.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
        logger.LogInformation("Đã gửi email '{Subject}' đến {Email}", subject, email);
    }
}
// Dùng khi chưa cấu hình SMTP: ghi nội dung email (kèm liên kết) ra log để thử nghiệm
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        logger.LogWarning("Chưa cấu hình Smtp – email không được gửi. Đến: {Email} | Tiêu đề: {Subject} | Nội dung: {Body}",
            email, subject, htmlMessage);
        return Task.CompletedTask;
    }
}
