using System.Text.Encodings.Web;
namespace WebBanHang.Helpers;
// Khung email chung. Dùng bảng và style trực tiếp vì nhiều ứng dụng mail không đọc CSS ngoài.
public static class EmailTemplate
{
    public static string Build(string title, string message, string buttonText, string url)
    {
        var encode = HtmlEncoder.Default;
        var link = encode.Encode(url);
        return $"""
            <table width="100%" cellpadding="0" cellspacing="0" style="background:#f0ebfb;padding:32px 16px;font-family:'Segoe UI',Arial,sans-serif;color:#221a33"><tr><td align="center">
              <table width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;background:#ffffff;border-radius:14px">
                <tr><td style="background:#34235f;border-radius:14px 14px 0 0;padding:22px 32px;color:#ffffff;font-size:22px;font-weight:700">Nova Store</td></tr>
                <tr><td style="padding:32px">
                  <h1 style="margin:0 0 12px;font-size:21px">{encode.Encode(title)}</h1>
                  <p style="margin:0 0 24px;font-size:15px;line-height:1.6">{encode.Encode(message)}</p>
                  <a href="{link}" style="display:inline-block;background:#5b3fa8;color:#ffffff;padding:13px 26px;border-radius:10px;font-weight:600;text-decoration:none">{encode.Encode(buttonText)}</a>
                  <p style="margin:24px 0 0;font-size:13px;line-height:1.6;color:#645c76">Nếu nút không bấm được, mở liên kết này:<br><a href="{link}" style="color:#5b3fa8;word-break:break-all">{link}</a></p>
                  <p style="margin:16px 0 0;font-size:13px;color:#645c76">Bỏ qua email này nếu bạn không yêu cầu.</p>
                </td></tr>
              </table>
            </td></tr></table>
            """;
    }
}
