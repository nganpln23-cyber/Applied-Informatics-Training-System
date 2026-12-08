using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.Helpers
{
    public static class FileUploadHelper
    {
        private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB

        private static readonly Dictionary<string, byte[][]> FileSignatures = new()
        {
            { ".pdf", new[] { new byte[] { 0x25, 0x50, 0x44, 0x46 } } },
            { ".docx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".xlsx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".pptx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".zip", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 }, new byte[] { 0x50, 0x4B, 0x05, 0x06 } } }
        };

        public static async Task<(bool IsSuccess, string ErrorMessage, string FilePath, string OriginalFileName)> SaveFileAsync(
            IFormFile? file,
            string subFolder,
            string webRootPath)
        {
            if (file == null || file.Length == 0)
                return (false, "Please select a file to upload.", string.Empty, string.Empty);

            if (file.Length > MaxFileSize)
                return (false, "File size exceeds the 20MB limit.", string.Empty, string.Empty);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!FileSignatures.ContainsKey(ext))
                return (false, "Only .docx, .xlsx, .pptx, .pdf, and .zip files are allowed.", string.Empty, string.Empty);

            // Validate Magic Bytes
            using (var stream = file.OpenReadStream())
            {
                var signatures = FileSignatures[ext];
                var maxHeaderLength = signatures.Max(s => s.Length);
                var headerBytes = new byte[maxHeaderLength];
                var bytesRead = await stream.ReadAsync(headerBytes, 0, maxHeaderLength);

                bool isValidSignature = signatures.Any(sig =>
                    bytesRead >= sig.Length && headerBytes.Take(sig.Length).SequenceEqual(sig));

                if (!isValidSignature)
                    return (false, "File content does not match its declared extension.", string.Empty, string.Empty);
            }

            var uploadDir = Path.Combine(webRootPath, "uploads", subFolder);
            Directory.CreateDirectory(uploadDir);

            var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadDir, uniqueFileName);

            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            var relativePath = $"/uploads/{subFolder}/{uniqueFileName}";
            return (true, string.Empty, relativePath, Path.GetFileName(file.FileName));
        }

        public static void DeleteFile(string? relativePath, string webRootPath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return;

            var cleanPath = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRootPath, cleanPath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}