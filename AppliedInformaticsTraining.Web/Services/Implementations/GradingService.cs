using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>Pure grading rules (Member 3). No database access, so it is easy to unit test and explain in the report.</summary>
public class GradingService : IGradingService
{
    public bool IsCorrect(QuestionType type, IReadOnlyCollection<int> correctOptionIds, IReadOnlyCollection<int> selectedOptionIds)
    {
        if (correctOptionIds.Count == 0 || selectedOptionIds.Count == 0)
        {
            return false;
        }

        var selected = selectedOptionIds.Distinct().ToHashSet();
        if (type == QuestionType.SingleChoice && selected.Count != 1)
        {
            return false;
        }

        // Exact match for both question types: all correct options and nothing else.
        return selected.SetEquals(correctOptionIds);
    }

    public ExamScore CalculateScore(int correctCount, int totalQuestions, decimal passScore)
    {
        if (totalQuestions <= 0)
        {
            return new ExamScore(0, 0, 0, false);
        }

        correctCount = Math.Clamp(correctCount, 0, totalQuestions);
        var score = Math.Round(correctCount * 100m / totalQuestions, 2, MidpointRounding.AwayFromZero);
        return new ExamScore(correctCount, totalQuestions, score, score >= passScore);
    }
}
