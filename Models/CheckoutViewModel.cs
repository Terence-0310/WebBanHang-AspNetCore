using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace WebBanHang.Models;
// Form đặt hàng: chỉ gồm các trường khách được nhập (không nhận giá, tổng tiền, UserId từ trình duyệt)
public class CheckoutViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận")]
    [StringLength(100, ErrorMessage = "Tên người nhận tối đa 100 ký tự")]
    [Display(Name = "Người nhận")]
    public string CustomerName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"(0|\+84)[0-9]{9}", ErrorMessage = "Số điện thoại gồm 10 số bắt đầu bằng 0, hoặc dạng +84")]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự")]
    [Display(Name = "Địa chỉ giao hàng")]
    public string ShippingAddress { get; set; } = string.Empty;
    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    [Display(Name = "Ghi chú")]
    public string? Notes { get; set; }
    [EnumDataType(typeof(PaymentMethod), ErrorMessage = "Vui lòng chọn cách thanh toán")]
    [Display(Name = "Cách thanh toán")]
    public PaymentMethod PaymentMethod { get; set; }
    // Tổng tiền khách nhìn thấy lúc bấm đặt hàng: chỉ để phát hiện thay đổi, không dùng để tính tiền
    public decimal ExpectedTotal { get; set; }
    [BindNever]
    public ShoppingCart Cart { get; set; } = new();
}
