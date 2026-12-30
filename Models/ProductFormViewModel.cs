using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebBanHang.Attributes;
namespace WebBanHang.Models;
public class ProductFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự")]
    [Display(Name = "Tên sản phẩm")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập giá")]
    [Range(1000, 1_000_000_000, ErrorMessage = "Giá từ 1.000 đến 1.000.000.000")]
    [Display(Name = "Giá")]
    public decimal Price { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tồn kho")]
    [Range(0, 100_000, ErrorMessage = "Tồn kho từ 0 đến 100.000")]
    [Display(Name = "Tồn kho")]
    public int Stock { get; set; }
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
    [Display(Name = "Danh mục")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục")]
    public int CategoryId { get; set; }
    // Phiên bản dòng đọc được lúc GET, gửi lại khi POST để kiểm tra xung đột
    public byte[] RowVersion { get; set; } = [];
    [BindNever]
    public string? ImageUrl { get; set; }
    [BindNever]
    public List<ProductImage> ExistingImages { get; set; } = [];
    // Id các ảnh phụ người dùng chọn xóa khi cập nhật
    public List<int> RemoveImageIds { get; set; } = [];
    [Display(Name = "Ảnh đại diện")]
    [AllowedExtensions(".jpg", ".jpeg", ".png", ".webp")]
    [MaxFileSize(2 * 1024 * 1024)]
    public IFormFile? ImageFile { get; set; }
    [Display(Name = "Ảnh phụ")]
    [AllowedExtensions(".jpg", ".jpeg", ".png", ".webp")]
    [MaxFileSize(2 * 1024 * 1024)]
    public List<IFormFile> ImageFiles { get; set; } = [];
}
