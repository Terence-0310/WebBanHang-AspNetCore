namespace WebBanHang.Services;
public class LocalImageStorage(IWebHostEnvironment env) : IImageStorage
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxBytes = 2 * 1024 * 1024;
    public bool IsValid(IFormFile file, out string error)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            error = "Chỉ chấp nhận ảnh JPG, JPEG, PNG, WEBP";
            return false;
        }
        if (file.Length == 0 || file.Length > MaxBytes)
        {
            error = "Dung lượng ảnh phải lớn hơn 0 và tối đa 2 MB";
            return false;
        }
        if (!HasImageSignature(file, extension))
        {
            error = "Nội dung file không phải là ảnh hợp lệ";
            return false;
        }
        error = string.Empty;
        return true;
    }
    public async Task<string> SaveAsync(IFormFile file)
    {
        if (!IsValid(file, out var error)) throw new InvalidOperationException(error);
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{extension}";
        var folder = Path.Combine(env.WebRootPath, "images");
        Directory.CreateDirectory(folder);
        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return $"/images/{fileName}";
    }
    public void Delete(string? url)
    {
        // Chỉ xóa file nằm trong wwwroot/images; bỏ qua ảnh mặc định
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/images/") || url == "/images/no-image.png") return;
        var folder = Path.GetFullPath(Path.Combine(env.WebRootPath, "images"));
        var path = Path.GetFullPath(Path.Combine(env.WebRootPath, url.TrimStart('/')));
        if (!path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
        if (File.Exists(path)) File.Delete(path);
    }
    private static bool HasImageSignature(IFormFile file, string extension)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        if (stream.ReadAtLeast(header, 12, throwOnEndOfStream: false) < 12) return false;
        bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        bool isPng = header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        bool isWebp = header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8);
        return extension switch { ".jpg" or ".jpeg" => isJpeg, ".png" => isPng, ".webp" => isWebp, _ => false };
    }
}
