using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.ViewModels.StudyGames;

namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>Review games (GĐ12): flashcards, matching, fill in the blank, true/false, ordering.</summary>
public interface IStudyGameService
{
    Task<GameIndexViewModel> SearchAsync(GameFilter filter, string userId, bool isAdmin, CancellationToken ct = default);
    Task<GameFormViewModel> NewFormAsync(int? topicId, CancellationToken ct = default);
    Task<GameFormViewModel?> GetFormAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);
    Task FillLookupsAsync(GameFormViewModel form, CancellationToken ct = default);
    Task<(OperationResult Result, int Id)> SaveAsync(GameFormViewModel form, string userId, bool isAdmin, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);
    Task<GameDetailsViewModel?> GetDetailsAsync(int id, string userId, bool isAdmin, CancellationToken ct = default);

    Task<GameCatalogViewModel> GetCatalogAsync(string learnerId, CancellationToken ct = default);
    /// <summary>Null when the game is not published or not part of the learner's open classes.</summary>
    Task<GamePlayViewModel?> GetPlayAsync(int id, string learnerId, CancellationToken ct = default);
    /// <summary>Grades on the server and stores the play. Returns the play id, or null when the game cannot be played.</summary>
    Task<int?> SubmitAsync(int id, GameAnswers answers, string learnerId, CancellationToken ct = default);
    Task<GameResultViewModel?> GetResultAsync(int playId, string learnerId, CancellationToken ct = default);
}

/// <summary>Quick timed quiz on a topic's question bank with a class leaderboard (GĐ12).</summary>
public interface IQuickQuizService
{
    public const int QuestionCount = 10;
    public const int MinQuestions = 5;
    public const int SecondsPerQuestion = 12;
    /// <summary>Network delay allowed after the time limit before the answers are no longer accepted.</summary>
    public const int GraceSeconds = 5;

    /// <summary>Starts a run (or resumes the learner's unfinished run of the same topic). Fails when the topic is not playable.</summary>
    Task<(OperationResult Result, int RunId)> StartAsync(int topicId, string learnerId, CancellationToken ct = default);
    Task<QuickQuizPlayViewModel?> GetPlayAsync(int runId, string learnerId, CancellationToken ct = default);
    /// <summary>Grades the run (answers: question id → option id). Already submitted runs are left unchanged.</summary>
    Task<bool> SubmitAsync(int runId, IReadOnlyDictionary<int, int> answers, string learnerId, CancellationToken ct = default);
    Task<QuickQuizResultViewModel?> GetResultAsync(int runId, string learnerId, CancellationToken ct = default);
    /// <summary>Ranking among the learners of the viewer's classes of the topic's module. Null when the topic is not available.</summary>
    Task<LeaderboardViewModel?> GetLeaderboardAsync(int topicId, string learnerId, CancellationToken ct = default);
    Task<StaffLeaderboardViewModel> GetStaffLeaderboardAsync(int? classId, int? topicId, string userId, bool isAdmin, CancellationToken ct = default);
}
