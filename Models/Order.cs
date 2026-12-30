using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebBanHang.Models;
public class Order
{
    public int Id { get; set; }
    // Cho phép null: nếu tài khoản bị xóa, đơn hàng vẫn được giữ lại
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    // Các mốc thời gian của đơn lưu theo giờ UTC, đổi sang giờ Việt Nam khi hiển thị (ToVietnamTime)
    [Display(Name = "Ngày đặt")]
    public DateTime OrderDate { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Tổng tiền")]
    public decimal TotalPrice { get; set; }
    // Chép lại mã và số tiền đã giảm; TotalPrice là số tiền khách phải trả (đã trừ Discount)
    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }
    [StringLength(20)]
    public string? CouponCode { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal Discount { get; set; }
    [NotMapped]
    public decimal Subtotal => TotalPrice + Discount;
    [Display(Name = "Thanh toán")]
    public PaymentMethod PaymentMethod { get; set; }
    // Mã riêng của đơn, khách ghi trong nội dung chuyển khoản; đơn VNPay dùng làm mã giao dịch; đơn COD không có
    [StringLength(20)]
    public string? PaymentCode { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal PaidAmount { get; set; }
    public DateTime? PaidAt { get; set; }   // khác null: đã nhận đủ tiền trả trước
    [NotMapped]
    public bool AwaitingPayment => PaymentMethod != PaymentMethod.Cod && PaidAt is null && Status == OrderStatus.Pending;
    [NotMapped]
    public bool NeedsRefund => Status == OrderStatus.Cancelled && PaidAmount > 0;
    [Display(Name = "Trạng thái")]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    [Required, StringLength(100)]
    [Display(Name = "Người nhận")]
    public string CustomerName { get; set; } = string.Empty;
    [Required, StringLength(15)]
    [Display(Name = "Số điện thoại")]
    public string PhoneNumber { get; set; } = string.Empty;
    [Required, StringLength(250)]
    [Display(Name = "Địa chỉ giao hàng")]
    public string ShippingAddress { get; set; } = string.Empty;
    [StringLength(500)]
    [Display(Name = "Ghi chú")]
    public string? Notes { get; set; }
    public List<OrderDetail> OrderDetails { get; set; } = [];
}
