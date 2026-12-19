using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.StudyGames;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public static class StudyGameAuditActions
{
    public const string Created = "Study game created";
    public const string Updated = "Study game updated";
    public const string Deleted = "Study game deleted";
}

/// <summary>Shared helpers for games: answer comparison, the blank marker, shuffling.</summary>
public static partial class StudyGameRules
{
    public const string Blank = "___";

    /// <summary>Min / max number of items per game type.</summary>
    public static (int Min, int Max) Limits(StudyGameType type) => type switch
    {
        StudyGameType.Matching => (3, 12),
        StudyGameType.Ordering => (3, 12),
        _ => (2, 60)
    };

    /// <summary>"Trim, one space, lower case, Unicode NFC" so "  Ctrl+B " matches "ctrl+b".</summary>
    public static string Normalize(string? s) =>
        Spaces().Replace((s ?? string.Empty).Normalize(NormalizationForm.FormC), " ").Trim().ToLower(CultureInfo.InvariantCulture);

    /// <summary>Accepted answers of a fill-in-the-blank item ("SUM|sum()" → two answers).</summary>
    public static IEnumerable<string> Alternatives(string? answer) =>
        (answer ?? string.Empty).Split('|').Select(a => a.Trim()).Where(a => a.Length > 0);

    /// <summary>Any run of 3 or more underscores becomes the blank marker.</summary>
    public static string NormalizeBlank(string prompt) => Underscores().Replace(prompt, Blank);

    public static List<T> Shuffle<T>(IEnumerable<T> source)
    {
        var list = source.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"_{3,}")]
    private static partial Regex Underscores();
}

public class StudyGameService(ApplicationDbContext db, IClassAccessService classAccess, IAuditService audit) : IStudyGameService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ------------------------------------------------------------------ authoring

    public async Task<GameIndexViewModel> SearchAsync(GameFilter filter, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var q = db.StudyGames.AsNoTracking().AsQueryable();
        if (!isAdmin) q = q.Where(g => g.IsPublished || g.CreatedById == userId);
        if (filter.Mine) q = q.Where(g => g.CreatedById == userId);
        if (filter.TopicId is { } t) q = q.Where(g => g.TopicId == t);
        if (filter.Type is { } type) q = q.Where(g => g.Type == type);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            q = q.Where(g => g.Title.Contains(s) || g.Topic!.Name.Contains(s));
        }

        var projected = q.OrderBy(g => g.Topic!.Module!.Name).ThenBy(g => g.Topic!.DisplayOrder).ThenBy(g => g.Type).ThenBy(g => g.Title)
            .Select(g => new GameListItem(g.Id, g.Title, g.Type, g.Topic!.Module!.Name, g.Topic.Name, g.Items.Count, g.IsPublished,
                g.CreatedBy!.FullName, isAdmin || g.CreatedById == userId, g.UpdatedAt ?? g.CreatedAt,
                db.StudyGamePlays.Count(p => p.GameId == g.Id)));

        return new GameIndexViewModel
        {
            Games = await PaginatedList<GameListItem>.CreateAsync(projected, filter.Page, 20),
            Filter = filter,
            Topics = await TopicListAsync(filter.TopicId, ct)
        };
    }

    private async Task<SelectList> TopicListAsync(int? selected, CancellationToken ct)
    {
        var topics = await db.Topics.AsNoTracking().Where(t => t.IsActive && t.Module!.IsActive)
            .OrderBy(t => t.Module!.Name).ThenBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Select(t => new { t.TopicId, Name = t.Module!.Name + " / " + t.Name })
            .ToListAsync(ct);
        return new SelectList(topics, "TopicId", "Name", selected);
    }

    public async Task<GameFormViewModel> NewFormAsync(int? topicId, CancellationToken ct = default)
    {
        var form = new GameFormViewModel { TopicId = topicId ?? 0, Items = [new(), new(), new()] };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task<GameFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var game = await db.StudyGames.AsNoTracking().Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Id == id && (isAdmin || g.CreatedById == userId), ct);
        if (game is null) return null;
        var form = new GameFormViewModel
        {
            Id = game.Id, TopicId = game.TopicId, Type = game.Type, Title = game.Title, Description = game.Description,
            IsPublished = game.IsPublished,
            Items = game.Items.OrderBy(i => i.DisplayOrder).Select(i => new GameItemInput { Prompt = i.Prompt, Answer = i.Answer, IsTrue = i.IsTrue }).ToList()
        };
        await FillLookupsAsync(form, ct);
        return form;
    }

    public async Task FillLookupsAsync(GameFormViewModel form, CancellationToken ct = default) =>
        form.Topics = await TopicListAsync(form.TopicId, ct);

    /// <summary>Checks the rows for the game type and returns the items to store (empty rows are skipped).</summary>
    public static (string? Error, List<StudyGameItem> Items) BuildItems(StudyGameType type, IEnumerable<GameItemInput> inputs)
    {
        var rows = inputs.Where(i => !string.IsNullOrWhiteSpace(i.Prompt) || !string.IsNullOrWhiteSpace(i.Answer)).ToList();
        var (min, max) = StudyGameRules.Limits(type);
        if (rows.Count < min) return ($"Dạng này cần ít nhất {min} mục.", []);
        if (rows.Count > max) return ($"Dạng này tối đa {max} mục.", []);

        var items = new List<StudyGameItem>();
        for (var i = 0; i < rows.Count; i++)
        {
            var n = i + 1;
            var prompt = (rows[i].Prompt ?? string.Empty).Trim();
            var answer = string.IsNullOrWhiteSpace(rows[i].Answer) ? null : rows[i].Answer!.Trim();
            if (prompt.Length == 0) return ($"Mục {n}: chưa nhập nội dung.", []);

            switch (type)
            {
                case StudyGameType.Flashcard when answer is null:
                    return ($"Mục {n}: thẻ cần có mặt sau.", []);
                case StudyGameType.Matching when answer is null:
                    return ($"Mục {n}: cặp ghép cần có vế phải.", []);
                case StudyGameType.FillBlank:
                    prompt = StudyGameRules.NormalizeBlank(prompt);
                    var blanks = prompt.Split(StudyGameRules.Blank).Length - 1;
                    if (blanks != 1) return ($"Mục {n}: câu điền khuyết phải có đúng một chỗ trống \"{StudyGameRules.Blank}\".", []);
                    if (!StudyGameRules.Alternatives(answer).Any()) return ($"Mục {n}: hãy nhập đáp án cho chỗ trống.", []);
                    answer = string.Join("|", StudyGameRules.Alternatives(answer));
                    break;
                case StudyGameType.Ordering:
                    answer = null;
                    break;
            }
            items.Add(new StudyGameItem { DisplayOrder = n, Prompt = prompt, Answer = answer, IsTrue = type == StudyGameType.TrueFalse && rows[i].IsTrue });
        }

        // Matching and ordering compare texts, so they must be unique to be gradable.
        if (type is StudyGameType.Matching or StudyGameType.Ordering)
        {
            if (items.GroupBy(i => StudyGameRules.Normalize(i.Prompt)).Any(g => g.Count() > 1))
                return (type == StudyGameType.Ordering ? "Các bước không được trùng nhau." : "Các vế trái không được trùng nhau.", []);
            if (type == StudyGameType.Matching && items.GroupBy(i => StudyGameRules.Normalize(i.Answer)).Any(g => g.Count() > 1))
                return ("Các vế phải không được trùng nhau.", []);
        }
        return (null, items);
    }

    public async Task<(OperationResult Result, int Id)> SaveAsync(GameFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(form.Type)) return (OperationResult.Fail(nameof(form.Type), "Dạng trò chơi không hợp lệ."), 0);
        if (!await db.Topics.AnyAsync(t => t.TopicId == form.TopicId && t.IsActive && t.Module!.IsActive, ct))
            return (OperationResult.Fail(nameof(form.TopicId), "Hãy chọn một chủ đề đang hoạt động."), 0);
        var (error, items) = BuildItems(form.Type, form.Items);
        if (error != null) return (OperationResult.Fail(error), 0);

        StudyGame? game;
        if (form.Id == 0)
        {
            game = new StudyGame { CreatedById = userId };
            db.StudyGames.Add(game);
        }
        else
        {
            game = await db.StudyGames.Include(g => g.Items)
                .FirstOrDefaultAsync(g => g.Id == form.Id && (isAdmin || g.CreatedById == userId), ct);
            if (game is null) return (OperationResult.Fail("Không tìm thấy trò chơi hoặc bạn không có quyền sửa."), 0);
            db.StudyGameItems.RemoveRange(game.Items);
            game.UpdatedAt = DateTime.UtcNow;
        }

        game.TopicId = form.TopicId;
        game.Type = form.Type;
        game.Title = form.Title.Trim();
        game.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        game.IsPublished = form.IsPublished;
        foreach (var i in items) game.Items.Add(i);

        await db.SaveChangesAsync(ct);
        await audit.LogAsync(form.Id == 0 ? StudyGameAuditActions.Created : StudyGameAuditActions.Updated, $"StudyGame #{game.Id}",
            $"{game.Title} ({EnumDisplay(game.Type)}, {items.Count} mục{(game.IsPublished ? ", công bố" : ", nháp")})");
        return (OperationResult.Ok(), game.Id);
    }

    private static string EnumDisplay(StudyGameType type) => type switch
    {
        StudyGameType.Flashcard => "flashcard",
        StudyGameType.Matching => "ghép cặp",
        StudyGameType.FillBlank => "điền khuyết",
        StudyGameType.TrueFalse => "đúng/sai",
        StudyGameType.Ordering => "sắp xếp",
        _ => type.ToString()
    };

    public async Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var game = await db.StudyGames.FirstOrDefaultAsync(g => g.Id == id && (isAdmin || g.CreatedById == userId), ct);
        if (game is null) return OperationResult.Fail("Không tìm thấy trò chơi hoặc bạn không có quyền xoá.");
        db.StudyGames.Remove(game); // items and plays are removed with it (cascade)
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(StudyGameAuditActions.Deleted, $"StudyGame #{id}", game.Title);
        return OperationResult.Ok();
    }

    public async Task<GameDetailsViewModel?> GetDetailsAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var g = await db.StudyGames.AsNoTracking()
            .Where(g => g.Id == id && (isAdmin || g.CreatedById == userId || g.IsPublished))
            .Select(g => new
            {
                g.Id, g.Title, g.Type, g.Description, g.IsPublished, g.CreatedById, Creator = g.CreatedBy!.FullName,
                ModuleName = g.Topic!.Module!.Name, TopicName = g.Topic.Name,
                Items = g.Items.OrderBy(i => i.DisplayOrder).Select(i => new GameItemInput { Prompt = i.Prompt, Answer = i.Answer, IsTrue = i.IsTrue }).ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (g is null) return null;

        var plays = await db.StudyGamePlays.AsNoTracking().Where(p => p.GameId == id && p.Total > 0)
            .Select(p => new { p.LearnerId, p.Correct, p.Total }).ToListAsync(ct);
        return new GameDetailsViewModel
        {
            Id = g.Id, Title = g.Title, Type = g.Type, Description = g.Description, IsPublished = g.IsPublished,
            CanEdit = isAdmin || g.CreatedById == userId, CreatorName = g.Creator, ModuleName = g.ModuleName, TopicName = g.TopicName,
            Items = g.Items, Plays = plays.Count, Players = plays.Select(p => p.LearnerId).Distinct().Count(),
            AveragePercent = plays.Count == 0 ? 0 : (int)Math.Round(plays.Average(p => p.Correct * 100.0 / p.Total))
        };
    }

    // ------------------------------------------------------------------ learners

    /// <summary>Modules of the classes where the learner may still work (as for practice).</summary>
    private IQueryable<int> AllowedModuleIds(string learnerId)
    {
        var writable = classAccess.WritableClassIds(learnerId);
        return db.Classes.Where(c => writable.Contains(c.ClassId)).Select(c => c.ModuleId);
    }

    private IQueryable<StudyGame> Playable(string learnerId)
    {
        var modules = AllowedModuleIds(learnerId);
        return db.StudyGames.AsNoTracking().Where(g => g.IsPublished && g.Topic!.IsActive && g.Topic.Module!.IsActive
                                                       && modules.Contains(g.Topic.ModuleId));
    }

    public async Task<GameCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default)
    {
        var modules = AllowedModuleIds(learnerId);
        var topics = await db.Topics.AsNoTracking()
            .Where(t => t.IsActive && t.Module!.IsActive && modules.Contains(t.ModuleId))
            .Select(t => new { t.TopicId, t.Name, t.DisplayOrder, t.ModuleId, ModuleName = t.Module!.Name })
            .ToListAsync(ct);

        var games = await Playable(learnerId)
            .Select(g => new { g.Id, g.TopicId, g.Title, g.Type, g.Description, Items = g.Items.Count })
            .ToListAsync(ct);
        var gameIds = games.Select(g => g.Id).ToList();
        var plays = await db.StudyGamePlays.AsNoTracking()
            .Where(p => p.LearnerId == learnerId && gameIds.Contains(p.GameId) && p.Total > 0)
            .Select(p => new { p.GameId, p.Correct, p.Total })
            .ToListAsync(ct);
        var stats = plays.GroupBy(p => p.GameId)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Best: g.Max(p => (int)Math.Round(p.Correct * 100.0 / p.Total))));

        var topicIds = topics.Select(t => t.TopicId).ToList();
        var quizCounts = await QuickQuizService.Quizzable(db).Where(q => topicIds.Contains(q.TopicId))
            .GroupBy(q => q.TopicId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var quizBest = await db.QuickQuizRuns.AsNoTracking()
            .Where(r => r.LearnerId == learnerId && r.SubmittedAt != null && topicIds.Contains(r.TopicId))
            .GroupBy(r => r.TopicId).Select(g => new { g.Key, Best = g.Max(r => r.Score) })
            .ToDictionaryAsync(x => x.Key, x => x.Best, ct);

        var result = topics
            .Select(t => new
            {
                t.ModuleId, t.ModuleName, t.DisplayOrder,
                Topic = new GameCatalogTopic(t.TopicId, t.Name,
                    games.Where(g => g.TopicId == t.TopicId).OrderBy(g => g.Type).ThenBy(g => g.Title)
                        .Select(g => new GameCatalogItem(g.Id, g.Title, g.Type, g.Description, g.Items,
                            stats.TryGetValue(g.Id, out var s) ? s.Count : 0, stats.TryGetValue(g.Id, out var b) ? b.Best : null))
                        .ToList(),
                    quizCounts.GetValueOrDefault(t.TopicId), quizBest.TryGetValue(t.TopicId, out var qb) ? qb : null)
            })
            .Where(t => t.Topic.Games.Count > 0 || t.Topic.QuizQuestions >= IQuickQuizService.MinQuestions)
            .GroupBy(t => new { t.ModuleId, t.ModuleName })
            .OrderBy(g => g.Key.ModuleName)
            .Select(g => new GameCatalogModule(g.Key.ModuleId, g.Key.ModuleName,
                g.OrderBy(t => t.DisplayOrder).ThenBy(t => t.Topic.Name).Select(t => t.Topic).ToList()))
            .ToList();

        return new GameCatalogViewModel { Modules = result, QuizMinQuestions = IQuickQuizService.MinQuestions };
    }

    public async Task<GamePlayViewModel?> GetPlayAsync(int id, string learnerId, CancellationToken ct = default)
    {
        var g = await Playable(learnerId).Where(g => g.Id == id)
            .Select(g => new
            {
                g.Id, g.Title, g.Type, g.Description, g.TopicId, TopicName = g.Topic!.Name, ModuleName = g.Topic.Module!.Name,
                Items = g.Items.OrderBy(i => i.DisplayOrder).Select(i => new { i.Id, i.Prompt, i.Answer }).ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (g is null || g.Items.Count == 0) return null;

        IReadOnlyList<PlayItem> items;
        IReadOnlyList<string> options = [];
        switch (g.Type)
        {
            case StudyGameType.Flashcard:
                items = StudyGameRules.Shuffle(g.Items.Select(i => new PlayItem(i.Id, i.Prompt, Back: i.Answer)));
                break;
            case StudyGameType.Matching:
                items = StudyGameRules.Shuffle(g.Items.Select(i => new PlayItem(i.Id, i.Prompt)));
                options = StudyGameRules.Shuffle(g.Items.Select(i => i.Answer ?? string.Empty));
                break;
            case StudyGameType.FillBlank:
                items = StudyGameRules.Shuffle(g.Items.Select(i =>
                {
                    var at = i.Prompt.IndexOf(StudyGameRules.Blank, StringComparison.Ordinal);
                    return new PlayItem(i.Id, i.Prompt, Before: at < 0 ? i.Prompt : i.Prompt[..at],
                        After: at < 0 ? string.Empty : i.Prompt[(at + StudyGameRules.Blank.Length)..]);
                }));
                break;
            case StudyGameType.Ordering:
                items = [];
                var steps = g.Items.Select(i => i.Prompt).ToList();
                var shuffled = StudyGameRules.Shuffle(steps);
                // Never hand out the steps already in the right order.
                for (var tries = 0; tries < 5 && shuffled.SequenceEqual(steps); tries++) shuffled = StudyGameRules.Shuffle(steps);
                options = shuffled;
                break;
            default: // true / false: the statement only
                items = StudyGameRules.Shuffle(g.Items.Select(i => new PlayItem(i.Id, i.Prompt)));
                break;
        }

        return new GamePlayViewModel
        {
            GameId = g.Id, Title = g.Title, Type = g.Type, Description = g.Description, TopicId = g.TopicId,
            TopicName = g.TopicName, ModuleName = g.ModuleName, Items = items, Options = options
        };
    }

    /// <summary>Grades a game. Pure function so it can be reused for the result page and tested.</summary>
    public static (int Correct, List<GameResultLine> Lines) Grade(StudyGameType type, IReadOnlyList<StudyGameItem> items, GameAnswers answers)
    {
        var lines = new List<GameResultLine>();
        var ordered = items.OrderBy(i => i.DisplayOrder).ToList();
        switch (type)
        {
            case StudyGameType.Flashcard:
                foreach (var i in ordered)
                {
                    var known = answers.Known.Contains(i.Id);
                    lines.Add(new GameResultLine(i.Prompt, known ? "Đã nhớ" : "Chưa nhớ", i.Answer ?? string.Empty, known));
                }
                break;
            case StudyGameType.Matching:
                foreach (var i in ordered)
                {
                    var given = answers.Answers.GetValueOrDefault(i.Id);
                    lines.Add(new GameResultLine(i.Prompt, given, i.Answer ?? string.Empty,
                        given != null && StudyGameRules.Normalize(given) == StudyGameRules.Normalize(i.Answer)));
                }
                break;
            case StudyGameType.FillBlank:
                foreach (var i in ordered)
                {
                    var given = answers.Answers.GetValueOrDefault(i.Id);
                    var ok = !string.IsNullOrWhiteSpace(given) &&
                             StudyGameRules.Alternatives(i.Answer).Any(a => StudyGameRules.Normalize(a) == StudyGameRules.Normalize(given));
                    lines.Add(new GameResultLine(i.Prompt, given, string.Join(" / ", StudyGameRules.Alternatives(i.Answer)), ok));
                }
                break;
            case StudyGameType.TrueFalse:
                foreach (var i in ordered)
                {
                    var raw = answers.Answers.GetValueOrDefault(i.Id);
                    bool? given = raw == "true" ? true : raw == "false" ? false : null;
                    var expected = (i.IsTrue ? "Đúng" : "Sai") + (string.IsNullOrEmpty(i.Answer) ? string.Empty : " – " + i.Answer);
                    lines.Add(new GameResultLine(i.Prompt, given is null ? null : given.Value ? "Đúng" : "Sai", expected, given == i.IsTrue));
                }
                break;
            case StudyGameType.Ordering:
                for (var k = 0; k < ordered.Count; k++)
                {
                    var given = k < answers.Order.Count ? answers.Order[k] : null;
                    lines.Add(new GameResultLine($"Bước {k + 1}", given, ordered[k].Prompt,
                        given != null && StudyGameRules.Normalize(given) == StudyGameRules.Normalize(ordered[k].Prompt)));
                }
                break;
        }
        return (lines.Count(l => l.IsCorrect), lines);
    }

    public async Task<int?> SubmitAsync(int id, GameAnswers answers, string learnerId, CancellationToken ct = default)
    {
        var game = await Playable(learnerId).Include(g => g.Items).FirstOrDefaultAsync(g => g.Id == id, ct);
        if (game is null || game.Items.Count == 0) return null;

        // Keep only what belongs to this game, so the stored JSON stays small and clean.
        var ids = game.Items.Select(i => i.Id).ToHashSet();
        var clean = new GameAnswers
        {
            Answers = answers.Answers.Where(a => ids.Contains(a.Key) && a.Value != null)
                .ToDictionary(a => a.Key, a => a.Value.Length > 500 ? a.Value[..500] : a.Value),
            Order = answers.Order.Take(game.Items.Count).Select(o => o ?? string.Empty).ToList(),
            Known = answers.Known.Where(ids.Contains).Distinct().ToList(),
            Seconds = Math.Clamp(answers.Seconds, 0, 3 * 3600)
        };
        var (correct, lines) = Grade(game.Type, game.Items.ToList(), clean);

        var play = new StudyGamePlay
        {
            GameId = id, LearnerId = learnerId, Correct = correct, Total = game.Items.Count,
            DurationSeconds = clean.Seconds, ResultJson = JsonSerializer.Serialize(lines, Json)
        };
        db.StudyGamePlays.Add(play);
        await db.SaveChangesAsync(ct);
        return play.Id;
    }

    public async Task<GameResultViewModel?> GetResultAsync(int playId, string learnerId, CancellationToken ct = default)
    {
        var play = await db.StudyGamePlays.AsNoTracking()
            .Include(p => p.Game!).ThenInclude(g => g.Topic)
            .FirstOrDefaultAsync(p => p.Id == playId && p.LearnerId == learnerId, ct);
        if (play?.Game is null) return null;

        var lines = JsonSerializer.Deserialize<List<GameResultLine>>(play.ResultJson, Json) ?? [];
        var history = await db.StudyGamePlays.AsNoTracking().Where(p => p.GameId == play.GameId && p.LearnerId == learnerId && p.Total > 0)
            .Select(p => new { p.Correct, p.Total }).ToListAsync(ct);

        return new GameResultViewModel
        {
            PlayId = play.Id, GameId = play.GameId, Title = play.Game.Title, Type = play.Game.Type,
            TopicId = play.Game.TopicId, TopicName = play.Game.Topic?.Name ?? string.Empty,
            Correct = play.Correct, Total = play.Total, DurationSeconds = play.DurationSeconds, PlayedAt = play.PlayedAt,
            BestPercent = history.Count == 0 ? 0 : history.Max(h => (int)Math.Round(h.Correct * 100.0 / h.Total)),
            PlayCount = history.Count, Lines = lines
        };
    }
}
