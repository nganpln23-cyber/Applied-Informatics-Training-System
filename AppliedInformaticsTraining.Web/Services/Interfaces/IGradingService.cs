using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Score of a graded attempt. <see cref="Score"/> is a percentage rounded to 2 decimals.</summary>
public record ExamScore(int CorrectCount, int TotalQuestions, decimal Score, bool IsPassed);

/// <summary>
/// Server-side grading rules (Member 3).
/// <list type="bullet">
/// <item>Single-answer: correct when exactly the one correct option is selected.</item>
/// <item>Multiple-answer: <b>exact match</b> - every correct option and no wrong option must be selected. No partial credit.</item>
/// <item>No selection = wrong. Every question is worth the same.</item>
/// </list>
/// </summary>
public interface IGradingService
{
    bool IsCorrect(QuestionType type, IReadOnlyCollection<int> correctOptionIds, IReadOnlyCollection<int> selectedOptionIds);

    ExamScore CalculateScore(int correctCount, int totalQuestions, decimal passScore);
}
