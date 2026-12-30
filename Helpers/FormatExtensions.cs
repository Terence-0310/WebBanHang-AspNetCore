using System.Globalization;
namespace WebBanHang.Helpers;
public static class FormatExtensions
{
    private static readonly CultureInfo Vi = new("vi-VN");
    public static string ToVnd(this decimal value) => value.ToString("N0", Vi) + " đ";
    private static readonly TimeZoneInfo VnZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    // Ngày giờ trong CSDL là UTC, đổi sang giờ Việt Nam khi hiển thị
    public static DateTime ToVietnamTime(this DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), VnZone);
}
