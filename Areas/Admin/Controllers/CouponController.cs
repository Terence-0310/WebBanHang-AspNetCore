using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHang.Areas.Admin.Models;
using WebBanHang.Helpers;
using WebBanHang.Models;
using WebBanHang.Repositories;
namespace WebBanHang.Areas.Admin.Controllers;
[Area("Admin")]
[Authorize(Policy = SD.Policy_ManageCoupons)]   // chỉ Admin
public class CouponController(ICouponRepository couponRepository) : Controller
{
    public async Task<IActionResult> Index() => View(await couponRepository.GetAllAsync());
    public IActionResult Add() => View("Form", new CouponFormViewModel());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(CouponFormViewModel model)
    {
        model.Id = 0;
        await ValidateCodeAsync(model);
        if (!ModelState.IsValid) return View("Form", model);
        var coupon = new Coupon();
        CopyToCoupon(model, coupon);
        await couponRepository.AddAsync(coupon);
        TempData["Message"] = $"Đã thêm mã {coupon.Code}";
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Update(int id)
    {
        var coupon = await couponRepository.GetByIdAsync(id);
        if (coupon is null) return NotFound();
        return View("Form", new CouponFormViewModel
        {
            Id = coupon.Id, Code = coupon.Code, DiscountType = coupon.DiscountType, Value = coupon.Value,
            MaxDiscount = coupon.MaxDiscount, MinOrderTotal = coupon.MinOrderTotal,
            StartDate = coupon.StartDate, EndDate = coupon.EndDate,
            UsageLimit = coupon.UsageLimit, IsActive = coupon.IsActive,
            IsPublic = coupon.IsPublic, FirstOrderOnly = coupon.FirstOrderOnly, OncePerUser = coupon.OncePerUser
        });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, CouponFormViewModel model)
    {
        if (id != model.Id) return NotFound();
        var coupon = await couponRepository.GetByIdAsync(id);
        if (coupon is null) return NotFound();
        await ValidateCodeAsync(model);
        if (!ModelState.IsValid) return View("Form", model);
        CopyToCoupon(model, coupon);
        await couponRepository.UpdateAsync(coupon);
        TempData["Message"] = $"Đã cập nhật mã {coupon.Code}";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await couponRepository.DeleteAsync(id);   // đơn hàng cũ vẫn giữ tên mã và số tiền đã giảm
        TempData["Message"] = "Đã xóa mã giảm giá";
        return RedirectToAction(nameof(Index));
    }
    private async Task ValidateCodeAsync(CouponFormViewModel model)
    {
        if (await couponRepository.CodeExistsAsync(model.Code, model.Id))
            ModelState.AddModelError(nameof(model.Code), "Mã đã tồn tại");
    }
    private static void CopyToCoupon(CouponFormViewModel model, Coupon coupon)
    {
        coupon.Code = Coupon.Normalize(model.Code);
        coupon.DiscountType = model.DiscountType;
        coupon.Value = model.Value!.Value;
        coupon.MaxDiscount = model.DiscountType == DiscountType.Percent ? model.MaxDiscount : null;
        coupon.MinOrderTotal = model.MinOrderTotal!.Value;
        coupon.StartDate = model.StartDate?.Date;
        coupon.EndDate = model.EndDate?.Date;
        coupon.UsageLimit = model.UsageLimit;
        coupon.IsActive = model.IsActive;
        coupon.IsPublic = model.IsPublic;
        coupon.FirstOrderOnly = model.FirstOrderOnly;
        coupon.OncePerUser = model.OncePerUser;
    }
}
