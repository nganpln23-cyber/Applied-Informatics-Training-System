using AppliedInformaticsTraining.Web.ViewModels.Questions;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

public record QuestionImportError(int Row, string Message);

public class QuestionImportResult
{
    public int Added { get; set; }
    /// <summary>Questions that are already in the topic (same text), so importing a file twice adds nothing.</summary>
    public int Skipped { get; set; }
    public List<QuestionImportError> Errors { get; } = [];
}

/// <summary>Question bank to and from Excel (A07). Export and import use the same columns.</summary>
public interface IQuestionExchangeService
{
    /// <param name="ownerId">Null exports every question (administrators).</param>
    Task<byte[]> ExportAsync(QuestionFilterVm filter, string? ownerId, CancellationToken ct = default);

    Task<byte[]> TemplateAsync(CancellationToken ct = default);

    /// <summary>Saves every question of the file, or none when a row has an error.</summary>
    Task<QuestionImportResult> ImportAsync(Stream file, string userId, CancellationToken ct = default);
}
