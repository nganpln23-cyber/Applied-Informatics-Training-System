using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class QuestionImageService(IWebHostEnvironment environment) : IQuestionImageService
{
    private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly Dictionary<string, byte[][]> AllowedSignatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]] // "RIFF" header (followed by WEBP)
    };

    public async Task<ImageUploadResult> SaveQuestionImageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return new ImageUploadResult(false, ErrorMessage: "Uploaded image file is empty.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return new ImageUploadResult(false, ErrorMessage: "Image size must not exceed 2 MB.");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedSignatures.TryGetValue(ext, out var signatures))
        {
            return new ImageUploadResult(false, ErrorMessage: "Only .jpg, .jpeg, .png, and .webp images are allowed.");
        }

        byte[] header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
            if (bytesRead < 3 || !MatchesSignature(ext, header, bytesRead, signatures))
            {
                return new ImageUploadResult(false, ErrorMessage: "Invalid or corrupted image file content.");
            }
        }

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadFolder = Path.GetFullPath(Path.Combine(webRoot, "uploads", "questions"));
        Directory.CreateDirectory(uploadFolder);

        var safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullTargetPath = Path.GetFullPath(Path.Combine(uploadFolder, safeFileName));

        if (!fullTargetPath.StartsWith(uploadFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return new ImageUploadResult(false, ErrorMessage: "Invalid file path.");
        }

        await using var fileStream = new FileStream(fullTargetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(fileStream, cancellationToken);

        return new ImageUploadResult(true, RelativePath: $"/uploads/questions/{safeFileName}");
    }

    public void DeleteQuestionImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadFolder = Path.GetFullPath(Path.Combine(webRoot, "uploads", "questions"));
        var trimmed = relativePath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, trimmed));

        if (fullPath.StartsWith(uploadFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static bool MatchesSignature(string ext, byte[] header, int bytesRead, byte[][] signatures)
    {
        foreach (var sig in signatures)
        {
            if (bytesRead < sig.Length)
            {
                continue;
            }

            var prefixMatches = true;
            for (var i = 0; i < sig.Length; i++)
            {
                if (header[i] != sig[i])
                {
                    prefixMatches = false;
                    break;
                }
            }

            if (!prefixMatches)
            {
                continue;
            }

            if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
            {
                // RIFF....WEBP
                return bytesRead >= 12
                    && header[8] == (byte)'W'
                    && header[9] == (byte)'E'
                    && header[10] == (byte)'B'
                    && header[11] == (byte)'P';
            }

            return true;
        }

        return false;
    }
}