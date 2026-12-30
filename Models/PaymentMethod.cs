namespace WebBanHang.Models;
public enum PaymentMethod { Cod, BankTransfer, VnPay }
public static class PaymentMethodExtensions
{
    public static string ToLabel(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cod => "Thanh toán khi nhận hàng",
        PaymentMethod.BankTransfer => "Chuyển khoản qua mã QR",
        PaymentMethod.VnPay => "Thanh toán qua VNPay",
        _ => method.ToString()
    };
}
