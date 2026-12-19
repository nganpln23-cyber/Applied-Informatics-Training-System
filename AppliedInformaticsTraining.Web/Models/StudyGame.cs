using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Kind of review game (GĐ12). How <see cref="StudyGameItem"/> fields are used depends on it.</summary>
public enum StudyGameType
{
    /// <summary>Prompt = front of the card, Answer = back. The learner marks each card "remembered" or not.</summary>
    [Display(Name = "Flashcard")] Flashcard = 1,

    /// <summary>Prompt = left side, Answer = right side. The learner pairs them.</summary>
    [Display(Name = "Ghép cặp")] Matching = 2,

    /// <summary>Prompt = sentence with "___" for the blank, Answer = accepted answers separated by "|".</summary>
    [Display(Name = "Điền khuyết")] FillBlank = 3,

    /// <summary>Prompt = statement, IsTrue = whether it is correct.</summary>
    [Display(Name = "Đúng / Sai")] TrueFalse = 4,

    /// <summary>Prompt = one step; the correct order is DisplayOrder. The learner sorts the shuffled steps.</summary>
    [Display(Name = "Sắp xếp")] Ordering = 5
}

/// <summary>A review game of a topic, written by an instructor or an admin. Learners of the topic's classes play it.</summary>
public class StudyGame
{
    public int Id { get; set; }

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public StudyGameType Type { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>Draft games are visible to their author and admins only.</summary>
    public bool IsPublished { get; set; }

    [Required, StringLength(450)]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<StudyGameItem> Items { get; set; } = new List<StudyGameItem>();
}

public class StudyGameItem
{
    public int Id { get; set; }

    public int GameId { get; set; }
    public StudyGame? Game { get; set; }

    /// <summary>1-based. For ordering games this is the correct position.</summary>
    public int DisplayOrder { get; set; }

    [Required, StringLength(500)]
    public string Prompt { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Answer { get; set; }

    /// <summary>True / false games only.</summary>
    public bool IsTrue { get; set; }
}

/// <summary>One finished play of a game by a learner. Answers are kept so the result page can show every item.</summary>
public class StudyGamePlay
{
    public int Id { get; set; }

    public int GameId { get; set; }
    public StudyGame? Game { get; set; }

    [Required, StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;
    public ApplicationUser? Learner { get; set; }

    public int Correct { get; set; }
    public int Total { get; set; }
    public int DurationSeconds { get; set; }

    /// <summary>JSON list of graded lines (ViewModels/StudyGames GameResultLine), kept so the result page still shows
    /// them after the game is edited.</summary>
    public string ResultJson { get; set; } = "[]";

    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Quick timed quiz ("thi nhanh") on the published questions of one topic. Start time and question list are kept on
/// the server, so the time and the score used by the leaderboard cannot be changed by the browser.
/// </summary>
public class QuickQuizRun
{
    public int Id { get; set; }

    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    [Required, StringLength(450)]
    public string LearnerId { get; set; } = string.Empty;
    public ApplicationUser? Learner { get; set; }

    /// <summary>Question ids in the order shown, comma separated.</summary>
    [Required, StringLength(1000)]
    public string QuestionIds { get; set; } = string.Empty;

    public int TimeLimitSeconds { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }

    /// <summary>JSON: question id → chosen option id.</summary>
    public string? AnswersJson { get; set; }

    public int Correct { get; set; }
    public int Total { get; set; }
    public int DurationSeconds { get; set; }

    /// <summary>100 per correct answer plus a time bonus; used for ranking.</summary>
    public int Score { get; set; }
}
