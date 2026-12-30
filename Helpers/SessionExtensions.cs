using System.Text.Json;
namespace WebBanHang.Helpers;
// Session chỉ lưu được chuỗi/byte[] nên đối tượng được chuyển sang JSON trước khi lưu
public static class SessionExtensions
{
    public static void SetObjectAsJson(this ISession session, string key, object value)
        => session.SetString(key, JsonSerializer.Serialize(value));
    public static T? GetObjectFromJson<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        return json is null ? default : JsonSerializer.Deserialize<T>(json);
    }
}
