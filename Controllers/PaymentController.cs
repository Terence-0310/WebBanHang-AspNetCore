using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Models;
using WebBanHang.Services;
namespace WebBanHang.Controllers;
// Thanh toán trước: chuyển khoản mã VietQR (SePay báo khi tiền vào tài khoản) hoặc cổng VNPay
[Authorize]
public class PaymentController(IOrderService orderService, IPaymentService paymentService,
    VnPayOptions vnPayOptions, VnPayService vnPay, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Pay(int id)
    {
        var order = await orderService.GetByIdAsync(id, userManager.GetUserId(User) ?? string.Empty);
        if (order is null) return NotFound();
        if (order.AwaitingPayment && order.PaymentMethod == PaymentMethod.VnPay)
        {
            if (order.IsPaymentExpired)
            {
                TempData["Error"] = "Đơn hàng đã quá hạn thanh toán và sẽ tự hủy. Vui lòng đặt lại";
                return RedirectToAction("Details", "Order", new { id });
            }
            if (vnPayOptions.IsEnabled)
                return Redirect(vnPay.CreatePaymentUrl(order, Url.Action(nameof(VnPayReturn), "Payment", null, Request.Scheme)!, HttpContext.Connection.RemoteIpAddress));
            TempData["Error"] = "Cửa hàng đang tạm ngừng nhận thanh toán VNPay";
            return RedirectToAction("Details", "Order", new { id });
        }
        if (order.AwaitingPayment) return View(order);
        return order.PaidAt is not null && order.Status != OrderStatus.Cancelled
            ? RedirectToAction("OrderCompleted", "ShoppingCart", new { id })
            : RedirectToAction("Details", "Order", new { id });
    }
    // VNPay chuyển trình duyệt của khách về đây. Chữ ký HMAC-SHA512 chứng minh dữ liệu do VNPay gửi,
    // nên cập nhật đơn được ngay cả khi chạy localhost (nơi VNPay không gọi IPN tới được)
    [AllowAnonymous]
    public async Task<IActionResult> VnPayReturn()
    {
        var result = vnPay.ReadResult(Request.Query);
        if (result is null)
        {
            TempData["Error"] = "Kết quả thanh toán không hợp lệ nên đơn hàng không được cập nhật";
            return RedirectToAction("Index", "Order");
        }
        var (orderId, code) = await paymentService.RecordVnPayAsync(result);
        if (orderId is null) return NotFound();
        if (result.IsSuccess && code is "00" or "02") return RedirectToAction(nameof(Pay), new { id = orderId });
        TempData["Error"] = code == "04" ? "Số tiền thanh toán không khớp với đơn hàng. Vui lòng liên hệ cửa hàng"
            : result.IsCancelled ? "Bạn đã hủy thanh toán. Đơn hàng vẫn được giữ, có thể thanh toán lại"
            : "Thanh toán không thành công. Đơn hàng vẫn được giữ, có thể thanh toán lại";
        return RedirectToAction("Details", "Order", new { id = orderId });
    }
    // IPN URL khai báo với VNPay khi web có tên miền: https://ten-mien/api/payments/vnpay
    [AllowAnonymous]
    [HttpGet("/api/payments/vnpay")]
    public async Task<IActionResult> VnPayIpn()
    {
        var result = vnPay.ReadResult(Request.Query);
        var code = result is null ? "97" : (await paymentService.RecordVnPayAsync(result)).Code;
        var message = code switch
        {
            "00" => "Confirm Success", "01" => "Order not found", "02" => "Order already confirmed",
            "04" => "Invalid amount", _ => "Invalid signature"
        };
        return Content($$"""{"RspCode":"{{code}}","Message":"{{message}}"}""", "application/json");
    }
    // payment.js gọi vài giây một lần khi khách đang mở trang mã QR
    public async Task<IActionResult> Status(int id)
    {
        var order = await orderService.GetByIdAsync(id, userManager.GetUserId(User) ?? string.Empty);
        return order is null ? NotFound() : Json(new { waiting = order.AwaitingPayment, paid = order.PaidAmount });
    }
    // Địa chỉ khai báo trên SePay: https://ten-mien/api/payments/sepay (kiểu chứng thực API Key)
    [AllowAnonymous]
    [HttpPost("/api/payments/sepay"), RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> SePay([FromBody] SePayWebhook? data)
    {
        if (!paymentService.IsWebhookKeyValid(Request.Headers.Authorization)) return Unauthorized(new { success = false });
        if (data is null) return BadRequest(new { success = false });
        // Giao dịch không liên quan vẫn trả 200 để SePay không gửi lại
        var matched = data.TransferType == "in" && await paymentService.RecordAsync(data.Id.ToString(), data.TransferAmount, data.Content);
        return Ok(new { success = true, matched });
    }
}
public record SePayWebhook(JsonElement Id, string? TransferType, decimal TransferAmount, string? Content);
