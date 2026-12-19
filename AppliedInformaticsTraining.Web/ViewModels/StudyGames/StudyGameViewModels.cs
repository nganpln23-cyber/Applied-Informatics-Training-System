using System.ComponentModel.DataAnnotations;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppliedInformaticsTraining.Web.ViewModels.StudyGames;

// ------------------------------------------------------------------ authoring (Admin / Instructor)

public class GameFilter
{
    public string? Search { get; set; }
    public int? TopicId { get; set; }
    public StudyGameType? Type { get; set; }
    public bool Mine { get; set; }
    public int Page { get; set; } = 1;
}

public record GameListItem(int Id, string Title, StudyGameType Type, string ModuleName, string TopicName, int Items, bool IsPublished,
    string CreatorName, bool CanEdit, DateTime UpdatedAt, int Plays);

public class GameIndexViewModel
{
    public PaginatedList<GameListItem> Games { get; init; } = null!;
    public GameFilter Filter { get; init; } = new();
    public SelectList Topics { get; init; } = null!;
}

public class GameItemInput
{
    [StringLength(500, ErrorMessage = "Mỗi ô tối đa 500 ký tự.")]
    public string? Prompt { get; set; }

    [StringLength(500, ErrorMessage = "Mỗi ô tối đa 500 ký tự.")]
    public string? Answer { get; set; }

    public bool IsTrue { get; set; }
}

public class GameFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hãy chọn chủ đề.")]
    [Display(Name = "Chủ đề")]
    public int TopicId { get; set; }

    [Display(Name = "Dạng trò chơi")]
    public StudyGameType Type { get; set; } = StudyGameType.Flashcard;

    [Required(ErrorMessage = "Hãy nhập tên trò chơi.")]
    [StringLength(200, ErrorMessage = "Tên tối đa 200 ký tự.")]
    [Display(Name = "Tên trò chơi")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    [Display(Name = "Hướng dẫn / mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Công bố cho học viên")]
    public bool IsPublished { get; set; }

    public List<GameItemInput> Items { get; set; } = [];

    public SelectList? Topics { get; set; }
}

public class GameDetailsViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public StudyGameType Type { get; init; }
    public string ModuleName { get; init; } = string.Empty;
    public string TopicName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsPublished { get; init; }
    public bool CanEdit { get; init; }
    public string CreatorName { get; init; } = string.Empty;
    public IReadOnlyList<GameItemInput> Items { get; init; } = [];
    public int Plays { get; init; }
    public int Players { get; init; }
    public int AveragePercent { get; init; }
}

// ------------------------------------------------------------------ learners

public record GameCatalogItem(int Id, string Title, StudyGameType Type, string? Description, int Items, int Plays, int? BestPercent);

public record GameCatalogTopic(int TopicId, string Name, IReadOnlyList<GameCatalogItem> Games, int QuizQuestions, int? QuizBestScore);

public record GameCatalogModule(int ModuleId, string Name, IReadOnlyList<GameCatalogTopic> Topics);

public class GameCatalogViewModel
{
    public IReadOnlyList<GameCatalogModule> Modules { get; init; } = [];
    public int QuizMinQuestions { get; init; }
}

/// <summary>One thing to show in a game. Which fields are set depends on the game type; never carries the answer
/// except for flashcards (the back of the card is part of the game).</summary>
public record PlayItem(int Id, string Text, string? Back = null, string? Before = null, string? After = null);

public class GamePlayViewModel
{
    public int GameId { get; init; }
    public string Title { get; init; } = string.Empty;
    public StudyGameType Type { get; init; }
    public string? Description { get; init; }
    public string ModuleName { get; init; } = string.Empty;
    public string TopicName { get; init; } = string.Empty;
    public int TopicId { get; init; }
    /// <summary>Cards, statements, sentences or left items, shuffled.</summary>
    public IReadOnlyList<PlayItem> Items { get; init; } = [];
    /// <summary>Matching: right-hand texts; ordering: the steps. Shuffled, without ids.</summary>
    public IReadOnlyList<string> Options { get; init; } = [];
}

/// <summary>What the learner sends back from a game page.</summary>
public class GameAnswers
{
    /// <summary>Matching (left item id → right text), fill in the blank (id → text), true/false (id → "true"/"false").</summary>
    public Dictionary<int, string> Answers { get; set; } = [];

    /// <summary>Ordering: the steps in the order chosen.</summary>
    public List<string> Order { get; set; } = [];

    /// <summary>Flashcards: ids of the cards the learner remembered.</summary>
    public List<int> Known { get; set; } = [];

    /// <summary>Time spent as measured by the browser (only for information; games are not ranked).</summary>
    public int Seconds { get; set; }
}

public record GameResultLine(string Prompt, string? Given, string Expected, bool IsCorrect);

public class GameResultViewModel
{
    public int PlayId { get; init; }
    public int GameId { get; init; }
    public string Title { get; init; } = string.Empty;
    public StudyGameType Type { get; init; }
    public int TopicId { get; init; }
    public string TopicName { get; init; } = string.Empty;
    public int Correct { get; init; }
    public int Total { get; init; }
    public int Percent => Total == 0 ? 0 : (int)Math.Round(Correct * 100.0 / Total);
    public int DurationSeconds { get; init; }
    public DateTime PlayedAt { get; init; }
    public int BestPercent { get; init; }
    public int PlayCount { get; init; }
    public IReadOnlyList<GameResultLine> Lines { get; init; } = [];
}
