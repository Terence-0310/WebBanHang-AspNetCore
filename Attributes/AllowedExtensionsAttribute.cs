using System.ComponentModel.DataAnnotations;
namespace WebBanHang.Attributes;
public class AllowedExtensionsAttribute(params string[] extensions) : ValidationAttribute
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
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!extensions.Contains(extension))
                return new ValidationResult("Chỉ chấp nhận ảnh JPG, JPEG, PNG, WEBP");
        }
        return ValidationResult.Success;
    }
}
