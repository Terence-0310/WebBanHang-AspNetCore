using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using WebBanHang.Helpers;
namespace WebBanHang.Models;
public enum DiscountType
{
    [Display(Name = "Phần trăm (%)")] Percent,
    [Display(Name = "Số tiền (đ)")] Amount
}
public class Coupon
{
    public int Id { get; set; }
    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;   // luôn lưu chữ hoa, không trùng
    public DiscountType DiscountType { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal Value { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal? MaxDiscount { get; set; }          // mức giảm tối đa, dùng cho mã phần trăm
    [Column(TypeName = "decimal(18,2)")]
    public decimal MinOrderTotal { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }             // còn dùng được đến hết ngày này
    public int? UsageLimit { get; set; }               // null: không giới hạn lượt
    public int UsedCount { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPublic { get; set; } = true;         // false: không hiện trong danh sách, khách phải tự biết mã
    public bool FirstOrderOnly { get; set; }           // chỉ dùng cho đơn đầu tiên của tài khoản
    public bool OncePerUser { get; set; }              // mỗi tài khoản dùng một lần
    // Mã tặng riêng: chỉ tài khoản này dùng được. RewardForOrderId không trùng nên mỗi đơn chỉ được tặng một mã
    [StringLength(450)]
    public string? UserId { get; set; }
    public int? RewardForOrderId { get; set; }
    public const string RewardDescription = "giảm 10%, tối đa 1.000.000 đ";
    // Mã cảm ơn, tạo khi đơn hàng hoàn thành: dùng một lần trong 30 ngày
    public static Coupon CreateReward(string userId, int orderId, DateTime today) => new()
    {
        Code = "CAMON" + RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 8),
        DiscountType = DiscountType.Percent, Value = 10, MaxDiscount = 1_000_000,
        StartDate = today.Date, EndDate = today.Date.AddDays(30), UsageLimit = 1,
        UserId = userId, RewardForOrderId = orderId
    };
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();
    // Trả về lý do không dùng được, hoặc null nếu mã hợp lệ
    public string? GetError(decimal subtotal, DateTime now)
    {
        if (!IsActive) return "đã ngừng áp dụng";
        if (StartDate is not null && now < StartDate.Value.Date) return $"có hiệu lực từ {StartDate:dd/MM/yyyy}";
        if (EndDate is not null && now >= EndDate.Value.Date.AddDays(1)) return "đã hết hạn";
        if (UsageLimit is not null && UsedCount >= UsageLimit) return "đã hết lượt sử dụng";
        if (subtotal < MinOrderTotal) return $"chỉ áp dụng cho đơn từ {MinOrderTotal.ToVnd()}";
        return null;
    }
    public decimal CalculateDiscount(decimal subtotal)
    {
        var discount = DiscountType == DiscountType.Percent ? Math.Round(subtotal * Value / 100, 0) : Value;
        if (DiscountType == DiscountType.Percent && MaxDiscount is not null)
            discount = Math.Min(discount, MaxDiscount.Value);
        return Math.Min(discount, subtotal);   // không giảm quá giá trị đơn hàng
    }
    public string Describe() => DiscountType == DiscountType.Percent
        ? $"Giảm {Value:0.##}%" + (MaxDiscount is null ? "" : $", tối đa {MaxDiscount.Value.ToVnd()}")
        : $"Giảm {Value.ToVnd()}";
    public string DescribeConditions()
    {
        var parts = new List<string>();
        if (FirstOrderOnly) parts.Add("Đơn đầu tiên");
        if (MinOrderTotal > 0) parts.Add($"Đơn từ {MinOrderTotal.ToVnd()}");
        if (OncePerUser) parts.Add("Mỗi khách một lần");
        if (EndDate is not null) parts.Add($"Hạn dùng {EndDate:dd/MM/yyyy}");
        return parts.Count == 0 ? "Áp dụng cho mọi đơn hàng" : string.Join(" · ", parts);
    }
}
// Mã hiển thị cho khách; Note khác null là lý do chưa dùng được
public record CouponOffer(Coupon Coupon, string? Note);
