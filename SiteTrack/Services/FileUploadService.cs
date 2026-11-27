using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace SiteTrack.Services;

public record FileUploadResult(
    bool Success,
    string? RelativePath = null,
    string? ErrorMessage = null);

public interface IFileUploadService
{
    Task<FileUploadResult> SaveEvidenceFileAsync(
        IFormFile? file,
        string subfolder,
        bool allowPdf = true,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Validates uploaded evidence extensions and size, saving files safely under wwwroot/uploads/.
/// </summary>
public class FileUploadService : IFileUploadService
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    private static readonly HashSet<string> PdfExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf"
    };

    private readonly IWebHostEnvironment _environment;

    public FileUploadService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<FileUploadResult> SaveEvidenceFileAsync(
        IFormFile? file,
        string subfolder,
        bool allowPdf = true,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return new FileUploadResult(true, RelativePath: null);
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return new FileUploadResult(
                false,
                ErrorMessage: $"Evidence file size ({file.Length / 1024d / 1024d:N2} MB) exceeds the 5 MB limit.");
        }

        var extension = Path.GetExtension(file.FileName);
        var allowed = allowPdf
            ? ImageExtensions.Contains(extension) || PdfExtensions.Contains(extension)
            : ImageExtensions.Contains(extension);

        if (string.IsNullOrWhiteSpace(extension) || !allowed)
        {
            var supported = allowPdf ? "JPG, PNG, WEBP, or PDF" : "JPG, PNG, or WEBP";
            return new FileUploadResult(
                false,
                ErrorMessage: $"Unsupported file type '{extension}'. Allowed formats: {supported}.");
        }

        var cleanSubfolder = new string((subfolder ?? "general")
            .Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
            .ToArray());
        if (string.IsNullOrWhiteSpace(cleanSubfolder))
        {
            cleanSubfolder = "general";
        }

        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        var uploadDir = Path.Combine(webRoot, "uploads", cleanSubfolder);
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var physicalPath = Path.Combine(uploadDir, fileName);

        await using (var stream = new FileStream(physicalPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return new FileUploadResult(true, RelativePath: $"/uploads/{cleanSubfolder}/{fileName}");
    }
}
