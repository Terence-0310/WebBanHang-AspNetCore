using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Areas.Admin.Models;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Services;
namespace WebBanHang.Areas.Admin.Controllers;
[Area("Admin")]
[Authorize(Policy = SD.Policy_ManageOrders)]   // Admin, Employee
public class OrderController(IOrderService orderService, IPaymentService paymentService) : Controller
{
    private const int PageSize = 10;
    private const int MaxNoteLength = 250;
    // GET: /Admin/Order?keyword=...&status=...&page=...
    public async Task<IActionResult> Index(string? keyword, OrderStatus? status, int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await orderService.SearchPagedAsync(keyword, status, page, PageSize);
        return View(new OrderListViewModel
        {
            Orders = items, Keyword = keyword, Status = status,
            CurrentPage = page, PageSize = PageSize, TotalItems = total
        });
    }
    public async Task<IActionResult> Details(int id)
    {
        var order = await orderService.GetByIdAsync(id);
        return order is null ? NotFound() : View(order);
    }
    // Dùng khi đã thấy tiền trong sao kê mà hệ thống chưa tự ghi nhận
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(int id)
    {
        if (await paymentService.ConfirmManuallyAsync(id, User.Identity?.Name)) TempData["Message"] = $"Đơn hàng #{id}: đã nhận đủ tiền";
        else TempData["Error"] = "Đơn hàng này không chờ thanh toán";
        return RedirectToAction(nameof(Details), new { id });
    }
    // Web không tự chuyển tiền: cửa hàng hoàn tiền trên ngân hàng hoặc trang VNPay rồi ghi nhận ở đây
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Refund(int id, [FromQuery] decimal amount, string? note)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note?.Length > MaxNoteLength) TempData["Error"] = $"Ghi chú tối đa {MaxNoteLength} ký tự";
        else if (ModelState.IsValid && await orderService.RecordRefundAsync(id, amount, note, User.Identity?.Name))
            TempData["Message"] = $"Đơn hàng #{id}: đã hoàn {amount.ToVnd()}";
        else TempData["Error"] = "Đơn hàng không cần hoàn tiền hoặc số tiền vừa thay đổi. Vui lòng kiểm tra lại";
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? reason)
    {
        if (await orderService.GetByIdAsync(id) is null) return NotFound();
        reason = reason?.Trim();
        if (status == OrderStatus.Cancelled && (string.IsNullOrEmpty(reason) || reason.Length > MaxNoteLength))
        {
            TempData["Error"] = $"Vui lòng nhập lý do hủy đơn, tối đa {MaxNoteLength} ký tự";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ModelState.IsValid && await orderService.ChangeStatusAsync(id, status, User.Identity?.Name, reason))
            TempData["Message"] = $"Đơn hàng #{id}: {status.ToLabel()}";
        else
            TempData["Error"] = "Không thể chuyển trạng thái. Đơn hàng có thể vừa được người khác xử lý.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
