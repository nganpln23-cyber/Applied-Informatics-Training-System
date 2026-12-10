using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

public record ImageUploadResult(bool Succeeded, string? RelativePath = null, string? ErrorMessage = null);

public interface IQuestionImageService
{
    Task<ImageUploadResult> SaveQuestionImageAsync(IFormFile file, CancellationToken cancellationToken = default);
    void DeleteQuestionImage(string? relativePath);
}