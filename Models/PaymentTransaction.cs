using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebBanHang.Models;
// Mỗi lần ngân hàng báo có tiền là một dòng; TransactionId duy nhất nên một giao dịch không bị cộng hai lần
public class PaymentTransaction
{
    public int Id { get; set; }
    [Required, StringLength(64)]
    public string TransactionId { get; set; } = string.Empty;
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }
    [StringLength(500)]
    public string? Content { get; set; }
    public DateTime CreatedAt { get; set; }
}
