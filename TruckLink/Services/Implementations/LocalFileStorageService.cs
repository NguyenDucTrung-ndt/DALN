using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Dịch vụ lưu trữ tệp an toàn: tách ảnh công khai (wwwroot/uploads) và giấy tờ bảo mật (App_Data/private-docs).
/// Kiểm tra phần mở rộng, dung lượng tối đa 5 MB và chữ ký magic bytes.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf"
    };

    private readonly IWebHostEnvironment _environment;

    public LocalFileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SavePublicImageAsync(IFormFile file, string subFolder, CancellationToken cancellationToken = default)
    {
        ValidateFile(file, ImageExtensions);

        var safeFolder = SanitizeSegment(subFolder);
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";

        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var targetDir = Path.Combine(webRoot, "uploads", safeFolder);
        Directory.CreateDirectory(targetDir);

        var fullPath = Path.Combine(targetDir, fileName);
        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return $"/uploads/{safeFolder}/{fileName}";
    }

    public async Task<StoredFileResult> SavePrivateDocumentAsync(IFormFile file, int driverId, CancellationToken cancellationToken = default)
    {
        ValidateFile(file, DocumentExtensions);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";

        var targetDir = Path.Combine(_environment.ContentRootPath, "App_Data", "private-docs", driverId.ToString());
        Directory.CreateDirectory(targetDir);

        var fullPath = Path.Combine(targetDir, fileName);
        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var storedPath = $"private-docs/{driverId}/{fileName}";
        return new StoredFileResult(
            storedPath,
            Path.GetFileName(file.FileName),
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            file.Length);
    }

    public string? ResolvePrivateFilePath(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
        {
            return null;
        }

        var appDataRoot = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data"));
        var relative = storedPath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(appDataRoot, relative));

        if (!combined.StartsWith(appDataRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return File.Exists(combined) ? combined : null;
    }

    public void DeleteFileIfExists(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
        {
            return;
        }

        if (storedPath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var webRootFull = Path.GetFullPath(webRoot);
            var relative = storedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRootFull, relative));
            if (fullPath.StartsWith(webRootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return;
        }

        var privateFull = ResolvePrivateFilePath(storedPath);
        if (privateFull != null)
        {
            File.Delete(privateFull);
        }
    }

    private static void ValidateFile(IFormFile file, HashSet<string> allowedExtensions)
    {
        if (file == null || file.Length <= 0)
        {
            throw new InvalidOperationException("Tệp tải lên rỗng hoặc không hợp lệ.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new InvalidOperationException("Dung lượng tệp không được vượt quá 5 MB.");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !allowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException($"Định dạng tệp '{ext}' không được hỗ trợ.");
        }

        using var stream = file.OpenReadStream();
        Span<byte> header = stackalloc byte[12];
        var bytesRead = stream.Read(header);
        if (!HasValidMagicBytes(ext, header[..bytesRead]))
        {
            throw new InvalidOperationException("Nội dung tệp không khớp với định dạng ảnh hoặc PDF hợp lệ.");
        }
    }

    private static bool HasValidMagicBytes(string ext, ReadOnlySpan<byte> header)
    {
        if (header.Length < 4)
        {
            return false;
        }

        return ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            ".webp" => header.Length >= 12
                       && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                       && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }

    private static string SanitizeSegment(string segment)
    {
        var cleaned = new string(segment.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "misc" : cleaned.ToLowerInvariant();
    }
}
