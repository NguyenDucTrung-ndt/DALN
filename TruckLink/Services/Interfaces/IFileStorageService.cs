namespace TruckLink.Services.Interfaces;

public interface IFileStorageService
{
    Task<string> SavePublicImageAsync(IFormFile file, string subFolder, CancellationToken cancellationToken = default);
    Task<StoredFileResult> SavePrivateDocumentAsync(IFormFile file, int driverId, CancellationToken cancellationToken = default);
    string? ResolvePrivateFilePath(string storedPath);
    void DeleteFileIfExists(string? storedPath);
}

public record StoredFileResult(string StoredPath, string OriginalFileName, string ContentType, long FileSizeBytes);
