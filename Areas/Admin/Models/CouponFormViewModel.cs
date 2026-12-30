using System.ComponentModel.DataAnnotations;
using WebBanHang.Models;
namespace WebBanHang.Areas.Admin.Models;
// Không có UsedCount: số lượt đã dùng chỉ do hệ thống tính
public class CouponFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập mã")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Mã từ 3 đến 20 ký tự")]
    [RegularExpression("[A-Za-z0-9]+", ErrorMessage = "Mã chỉ gồm chữ không dấu và số")]
    [Display(Name = "Mã giảm giá")]
    public string Code { get; set; } = string.Empty;
    [Display(Name = "Kiểu giảm")]
    [EnumDataType(typeof(DiscountType), ErrorMessage = "Kiểu giảm không hợp lệ")]
    public DiscountType DiscountType { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập mức giảm")]
    [Range(1, 1_000_000_000, ErrorMessage = "Mức giảm từ 1 đến 1.000.000.000")]
    [Display(Name = "Mức giảm")]
    public decimal? Value { get; set; }
    [Range(1000, 1_000_000_000, ErrorMessage = "Giảm tối đa từ 1.000 đến 1.000.000.000")]
    [Display(Name = "Giảm tối đa (đ), chỉ dùng cho mã phần trăm")]
    public decimal? MaxDiscount { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập đơn tối thiểu (0 nếu không yêu cầu)")]
    [Range(0, 1_000_000_000, ErrorMessage = "Đơn tối thiểu từ 0 đến 1.000.000.000")]
    [Display(Name = "Đơn tối thiểu (đ)")]
    public decimal? MinOrderTotal { get; set; } = 0;
    [DataType(DataType.Date)]
    [Display(Name = "Ngày bắt đầu")]
    public DateTime? StartDate { get; set; }
    [DataType(DataType.Date)]
    [Display(Name = "Ngày kết thúc")]
    public DateTime? EndDate { get; set; }
    [Range(1, 1_000_000, ErrorMessage = "Số lượt từ 1 đến 1.000.000")]
    [Display(Name = "Số lượt dùng (để trống: không giới hạn)")]
    public int? UsageLimit { get; set; }
    [Display(Name = "Đang áp dụng")]
    public bool IsActive { get; set; } = true;
    [Display(Name = "Hiện trong danh sách mã cho khách")]
    public bool IsPublic { get; set; } = true;
    [Display(Name = "Chỉ dùng cho đơn hàng đầu tiên")]
    public bool FirstOrderOnly { get; set; }
    [Display(Name = "Mỗi tài khoản chỉ dùng một lần")]
    public bool OncePerUser { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DiscountType == DiscountType.Percent && Value > 100)
            yield return new ValidationResult("Giảm theo phần trăm tối đa là 100", [nameof(Value)]);
        if (EndDate < StartDate)
            yield return new ValidationResult("Ngày kết thúc phải từ ngày bắt đầu trở đi", [nameof(EndDate)]);
    }
}
