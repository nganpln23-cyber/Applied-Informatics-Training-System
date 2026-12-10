using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class QuestionSelectionService(ApplicationDbContext dbContext) : IQuestionSelectionService
{
    public async Task<IReadOnlyList<QuestionForAttemptDto>> GetQuestionsForSelectionAsync(
        int? topicId = null,
        QuestionDifficulty? difficulty = null,
        int? take = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Questions
            .AsNoTracking()
            .Where(q => q.IsPublished
                        && q.Topic != null
                        && q.Topic.IsActive
                        && q.Topic.Module != null
                        && q.Topic.Module.IsActive);

        if (topicId.HasValue)
        {
            query = query.Where(q => q.TopicId == topicId.Value);
        }

        if (difficulty.HasValue)
        {
            query = query.Where(q => q.Difficulty == difficulty.Value);
        }

        if (take.HasValue && take.Value > 0)
        {
            query = query.Take(take.Value);
        }

        return await query
            .Select(q => new QuestionForAttemptDto(
                q.QuestionId,
                q.TopicId,
                q.Difficulty,
                q.QuestionType,
                q.Content,
                q.ImagePath,
                q.AnswerOptions
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new QuestionOptionDto(
                        o.OptionId,
                        o.Content,
                        o.DisplayOrder))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }
}