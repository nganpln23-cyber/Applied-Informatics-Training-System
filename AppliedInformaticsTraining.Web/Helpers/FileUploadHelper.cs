using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.Helpers
{
    /// <summary>
    /// File storage for practical exercises (Member 4).
    /// Starter files, submissions and sample solutions live under App_Data/uploads (NOT web-accessible) and are only
    /// served by authorized controller actions, so a learner cannot download the starter of an exercise not assigned
    /// to them, someone else's work or the solution by URL.
    /// </summary>
    public static class FileUploadHelper
    {
        private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB

        public static readonly string[] OfficeExtensions = [".docx", ".xlsx", ".pptx"];

        /// <summary>
        /// What a learner may hand in for a practical exercise: the file of the exercise's own Office application
        /// (.docx for Word, .xlsx for Excel, .pptx for PowerPoint). A PDF export or another application's file cannot be
        /// graded against the checklist, so it is refused.
        /// </summary>
        public static string[] SubmissionExtensionsFor(Models.OfficeApp app) => app switch
        {
            Models.OfficeApp.Excel => [".xlsx"],
            Models.OfficeApp.PowerPoint => [".pptx"],
            _ => [".docx"]
        };

        private static readonly Dictionary<string, byte[][]> FileSignatures = new()
        {
            { ".pdf", new[] { new byte[] { 0x25, 0x50, 0x44, 0x46 } } },
            { ".docx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".xlsx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".pptx", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } } },
            { ".zip", new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 }, new byte[] { 0x50, 0x4B, 0x05, 0x06 } } }
        };

        /// <summary>Root for files that must not be publicly downloadable.</summary>
        public static string PrivateRoot(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "App_Data");

        /// <summary>
        /// Starter files used to be saved under wwwroot/uploads/starters, where anyone with the link could download them.
        /// Moves any such file to the private root; the stored relative path ("/uploads/starters/x") stays the same.
        /// </summary>
        public static int MoveLegacyStartersToPrivate(IWebHostEnvironment env)
        {
            if (string.IsNullOrEmpty(env.WebRootPath)) return 0;
            var publicDir = Path.Combine(env.WebRootPath, "uploads", "starters");
            if (!Directory.Exists(publicDir)) return 0;
            var privateDir = Path.Combine(PrivateRoot(env), "uploads", "starters");
            Directory.CreateDirectory(privateDir);
            var moved = 0;
            foreach (var file in Directory.GetFiles(publicDir))
            {
                var target = Path.Combine(privateDir, Path.GetFileName(file));
                if (File.Exists(target)) File.Delete(file);
                else File.Move(file, target);
                moved++;
            }
            return moved;
        }

        public static async Task<(bool IsSuccess, string ErrorMessage, string FilePath, string OriginalFileName)> SaveFileAsync(
            IFormFile? file,
            string subFolder,
            string rootPath,
            IReadOnlyCollection<string>? allowedExtensions = null)
        {
            if (file == null || file.Length == 0)
                return (false, "Vui lòng chọn tệp để tải lên.", string.Empty, string.Empty);

            if (file.Length > MaxFileSize)
                return (false, "Tệp vượt quá giới hạn 20MB.", string.Empty, string.Empty);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = allowedExtensions ?? FileSignatures.Keys;
            if (!FileSignatures.ContainsKey(ext) || !allowed.Contains(ext))
                return (false, $"Tệp {(ext.Length == 0 ? "không có đuôi" : ext)} không được nhận. Chỉ chấp nhận tệp {string.Join(", ", allowed)}.", string.Empty, string.Empty);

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
                    return (false, "Nội dung tệp không khớp với phần mở rộng.", string.Empty, string.Empty);
            }

            var uploadDir = Path.Combine(rootPath, "uploads", subFolder);
            Directory.CreateDirectory(uploadDir);

            var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadDir, uniqueFileName);

            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            var relativePath = $"/uploads/{subFolder}/{uniqueFileName}";
            // Keep only the file name part of the original name (no client path, no control characters).
            var originalName = Path.GetFileName(file.FileName);
            originalName = new string(originalName.Where(c => !char.IsControl(c)).ToArray());
            if (originalName.Length > 255) originalName = originalName[^255..];
            return (true, string.Empty, relativePath, originalName);
        }

        /// <summary>Maps a stored relative path to a full path under <paramref name="rootPath"/>; null if it escapes the root.</summary>
        public static string? ResolvePath(string? relativePath, string rootPath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return null;

            var root = Path.GetFullPath(rootPath);
            var cleanPath = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(root, cleanPath));
            return fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
        }

        public static void DeleteFile(string? relativePath, string rootPath)
        {
            var fullPath = ResolvePath(relativePath, rootPath);
            if (fullPath != null && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        public static string ContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".pdf" => "application/pdf",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
    }
}
