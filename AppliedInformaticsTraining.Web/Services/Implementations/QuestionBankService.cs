using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Questions;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class QuestionBankService(ApplicationDbContext dbContext) : IQuestionBankService
{
    public async Task<PagedResultVm<QuestionListItemVm>> GetPagedQuestionsAsync(
        QuestionFilterVm filter,
        string? currentUserId = null,
        bool onlyOwnedByUser = false,
        CancellationToken cancellationToken = default)
    {
        var query = Filter(dbContext, filter, onlyOwnedByUser ? currentUserId : null);

        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "oldest" => query.OrderBy(q => q.CreatedAt),
            "difficulty" => query.OrderBy(q => q.Difficulty).ThenByDescending(q => q.CreatedAt),
            "topic" => query.OrderBy(q => q.Topic!.Name).ThenByDescending(q => q.CreatedAt),
            _ => query.OrderByDescending(q => q.CreatedAt)
        };

        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuestionListItemVm
            {
                QuestionId = q.QuestionId,
                Content = q.Content,
                TopicId = q.TopicId,
                TopicName = q.Topic != null ? q.Topic.Name : string.Empty,
                ModuleName = q.Topic != null && q.Topic.Module != null ? q.Topic.Module.Name : string.Empty,
                Difficulty = q.Difficulty,
                QuestionType = q.QuestionType,
                IsPublished = q.IsPublished,
                OptionCount = q.AnswerOptions.Count,
                CorrectOptionCount = q.AnswerOptions.Count(o => o.IsCorrect),
                HasImage = !string.IsNullOrEmpty(q.ImagePath),
                CreatedByName = q.CreatedBy != null && !string.IsNullOrWhiteSpace(q.CreatedBy.FullName)
                    ? q.CreatedBy.FullName
                    : (q.CreatedBy != null ? q.CreatedBy.UserName ?? string.Empty : string.Empty),
                CreatedById = q.CreatedById,
                CreatedAt = q.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResultVm<QuestionListItemVm>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <summary>Questions matching the filters of the list page (also used by the Excel export).</summary>
    internal static IQueryable<Question> Filter(ApplicationDbContext dbContext, QuestionFilterVm filter, string? ownerId)
    {
        var query = dbContext.Questions
            .AsNoTracking()
            .Include(q => q.Topic!)
                .ThenInclude(t => t.Module)
            .Include(q => q.CreatedBy)
            .Include(q => q.AnswerOptions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(ownerId))
        {
            query = query.Where(q => q.CreatedById == ownerId);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var keyword = filter.SearchText.Trim();
            query = query.Where(q => q.Content.Contains(keyword));
        }

        if (filter.ModuleId.HasValue)
        {
            query = query.Where(q => q.Topic != null && q.Topic.ModuleId == filter.ModuleId.Value);
        }

        if (filter.TopicId.HasValue)
        {
            query = query.Where(q => q.TopicId == filter.TopicId.Value);
        }

        if (filter.Difficulty.HasValue)
        {
            query = query.Where(q => q.Difficulty == filter.Difficulty.Value);
        }

        if (filter.QuestionType.HasValue)
        {
            query = query.Where(q => q.QuestionType == filter.QuestionType.Value);
        }

        if (filter.IsPublished.HasValue)
        {
            query = query.Where(q => q.IsPublished == filter.IsPublished.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.CreatedById))
        {
            query = query.Where(q => q.CreatedById == filter.CreatedById);
        }

        return query;
    }

    public async Task<QuestionFormVm?> GetForEditAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var question = await dbContext.Questions
            .AsNoTracking()
            .Include(q => q.AnswerOptions)
            .FirstOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken);

        if (question is null)
        {
            return null;
        }

        if (!isAdmin && question.CreatedById != currentUserId)
        {
            return null;
        }

        return new QuestionFormVm
        {
            QuestionId = question.QuestionId,
            TopicId = question.TopicId,
            Content = question.Content,
            Difficulty = question.Difficulty,
            QuestionType = question.QuestionType,
            Explanation = question.Explanation,
            IsPublished = question.IsPublished,
            ExistingImagePath = question.ImagePath,
            Options = question.AnswerOptions
                .OrderBy(o => o.DisplayOrder)
                .Select(o => new AnswerOptionInputVm
                {
                    OptionId = o.OptionId,
                    Content = o.Content,
                    IsCorrect = o.IsCorrect,
                    DisplayOrder = o.DisplayOrder
                })
                .ToList()
        };
    }

    public async Task<OperationResult> CreateAsync(
        QuestionFormVm model,
        string createdById,
        CancellationToken cancellationToken = default)
    {
        var topicExists = await dbContext.Topics
            .AnyAsync(t => t.TopicId == model.TopicId, cancellationToken);
        if (!topicExists)
        {
            return OperationResult.Fail(nameof(model.TopicId), "Chủ đề đã chọn không tồn tại.");
        }

        var cleanedOptions = NormalizeOptions(model.Options);
        var validationError = ValidateOptions(model.QuestionType, cleanedOptions, model.IsPublished);
        if (validationError is not null)
        {
            return OperationResult.Fail(validationError);
        }

        var question = new Question
        {
            TopicId = model.TopicId,
            Content = model.Content.Trim(),
            Difficulty = model.Difficulty,
            QuestionType = model.QuestionType,
            Explanation = string.IsNullOrWhiteSpace(model.Explanation) ? null : model.Explanation.Trim(),
            ImagePath = model.ExistingImagePath,
            IsPublished = model.IsPublished,
            CreatedById = createdById,
            CreatedAt = DateTime.UtcNow,
            AnswerOptions = cleanedOptions.Select((opt, idx) => new AnswerOption
            {
                Content = opt.Content.Trim(),
                IsCorrect = opt.IsCorrect,
                DisplayOrder = idx + 1
            }).ToList()
        };

        dbContext.Questions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(
        QuestionFormVm model,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!model.QuestionId.HasValue)
        {
            return OperationResult.Fail("Thiếu mã câu hỏi.");
        }

        var question = await dbContext.Questions
            .Include(q => q.AnswerOptions)
            .FirstOrDefaultAsync(q => q.QuestionId == model.QuestionId.Value, cancellationToken);

        if (question is null)
        {
            return OperationResult.Fail("Không tìm thấy câu hỏi.");
        }

        if (!isAdmin && question.CreatedById != currentUserId)
        {
            return OperationResult.Fail("Bạn không có quyền sửa câu hỏi này.");
        }

        var topicExists = await dbContext.Topics
            .AnyAsync(t => t.TopicId == model.TopicId, cancellationToken);
        if (!topicExists)
        {
            return OperationResult.Fail(nameof(model.TopicId), "Chủ đề đã chọn không tồn tại.");
        }

        var cleanedOptions = NormalizeOptions(model.Options);
        var validationError = ValidateOptions(model.QuestionType, cleanedOptions, model.IsPublished);
        if (validationError is not null)
        {
            return OperationResult.Fail(validationError);
        }

        question.TopicId = model.TopicId;
        question.Content = model.Content.Trim();
        question.Difficulty = model.Difficulty;
        question.QuestionType = model.QuestionType;
        question.Explanation = string.IsNullOrWhiteSpace(model.Explanation) ? null : model.Explanation.Trim();
        question.IsPublished = model.IsPublished;
        question.UpdatedAt = DateTime.UtcNow;

        if (model.RemoveImage && model.ImageFile is null)
        {
            question.ImagePath = null;
        }

        else if (!string.IsNullOrWhiteSpace(model.ExistingImagePath))
        {
            question.ImagePath = model.ExistingImagePath;
        }

        dbContext.AnswerOptions.RemoveRange(question.AnswerOptions);
        question.AnswerOptions = cleanedOptions.Select((opt, idx) => new AnswerOption
        {
            QuestionId = question.QuestionId,
            Content = opt.Content.Trim(),
            IsCorrect = opt.IsCorrect,
            DisplayOrder = idx + 1
        }).ToList();

        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> TogglePublishAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var question = await dbContext.Questions
            .Include(q => q.AnswerOptions)
            .FirstOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken);

        if (question is null)
        {
            return OperationResult.Fail("Không tìm thấy câu hỏi.");
        }

        if (!isAdmin && question.CreatedById != currentUserId)
        {
            return OperationResult.Fail("Bạn không có quyền đổi trạng thái câu hỏi này.");
        }

        var targetPublished = !question.IsPublished;
        if (targetPublished)
        {
            var options = question.AnswerOptions
                .Select(o => new AnswerOptionInputVm { Content = o.Content, IsCorrect = o.IsCorrect })
                .ToList();
            var error = ValidateOptions(question.QuestionType, options, isPublished: true);
            if (error is not null)
            {
                return OperationResult.Fail(error);
            }
        }

        question.IsPublished = targetPublished;
        question.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(
        int questionId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var question = await dbContext.Questions
            .FirstOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken);

        if (question is null)
        {
            return OperationResult.Fail("Không tìm thấy câu hỏi.");
        }

        if (!isAdmin && question.CreatedById != currentUserId)
        {
            return OperationResult.Fail("Bạn không có quyền xoá câu hỏi này.");
        }

        dbContext.Questions.Remove(question);
        await dbContext.SaveChangesAsync(cancellationToken);

        return OperationResult.Ok();
    }

    private static List<AnswerOptionInputVm> NormalizeOptions(List<AnswerOptionInputVm>? options)
    {
        if (options is null)
        {
            return [];
        }

        return options
            .Where(o => !string.IsNullOrWhiteSpace(o.Content))
            .OrderBy(o => o.DisplayOrder)
            .ToList();
    }

    internal static string? ValidateOptions(
        QuestionType questionType,
        List<AnswerOptionInputVm> validOptions,
        bool isPublished)
    {
        if (validOptions.Count < 2)
        {
            return "Câu hỏi phải có ít nhất 2 đáp án hợp lệ.";
        }

        var duplicate = validOptions
            .GroupBy(o => string.Join(' ', o.Content.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
                StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            return $"Hai đáp án trùng nội dung: \"{duplicate.Key}\". Mỗi đáp án phải khác nhau.";
        }

        var correctCount = validOptions.Count(o => o.IsCorrect);

        if (questionType == QuestionType.SingleChoice && correctCount != 1)
        {
            return "Câu một đáp án phải có đúng 1 đáp án đúng.";
        }

        if (questionType == QuestionType.MultipleChoice && correctCount < 2)
        {
            return "Câu nhiều đáp án phải có ít nhất 2 đáp án đúng.";
        }

        if (isPublished && correctCount == 0)
        {
            return "Không thể xuất bản câu hỏi chưa có đáp án đúng.";
        }

        return null;
    }
}