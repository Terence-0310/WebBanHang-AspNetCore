using System.ComponentModel.DataAnnotations;
namespace WebBanHang.Attributes;
public class MaxFileSizeAttribute(long maxBytes) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        IEnumerable<IFormFile> files = value switch
        {
            IFormFile file => new[] { file },
            IEnumerable<IFormFile> list => list,
            _ => Array.Empty<IFormFile>()
        };
        foreach (var file in files)
            if (file.Length == 0 || file.Length > maxBytes)
                return new ValidationResult($"Dung lượng mỗi ảnh phải lớn hơn 0 và tối đa {maxBytes / 1024 / 1024} MB");
        return ValidationResult.Success;
    }
}
