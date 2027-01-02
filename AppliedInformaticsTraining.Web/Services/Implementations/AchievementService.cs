using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Study;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class AchievementService(ApplicationDbContext db, TimeProvider clock) : IAchievementService
{
    // Different questions are counted, so answering the same question again and again earns nothing.
    private const int PracticePoint = 2, ExamPoint = 5, PassedExamPoint = 50, LessonPoint = 10, PracticalPoint = 30;

    private sealed record Stats(int Practice, int ExamCorrect, int ExamsPassed, int Lessons, int Practicals)
    {
        public int Points => Practice * PracticePoint + ExamCorrect * ExamPoint + ExamsPassed * PassedExamPoint
            + Lessons * LessonPoint + Practicals * PracticalPoint;
    }

    public async Task<AchievementsViewModel> GetAsync(string learnerId, CancellationToken ct = default)
    {
        // Classmates: active members of the classes this learner is in.
        var classIds = await db.ClassEnrollments.Where(e => e.LearnerId == learnerId && !e.IsDeleted).Select(e => e.ClassId).ToListAsync(ct);
        var people = await db.Users.AsNoTracking()
            .Where(u => u.Id == learnerId || (u.IsActive && db.ClassEnrollments.Any(e => e.LearnerId == u.Id && !e.IsDeleted && classIds.Contains(e.ClassId))))
            .Select(u => new { u.Id, u.FullName }).ToListAsync(ct);
        var stats = await GetStatsAsync(people.Select(p => p.Id).ToList(), ct);
        var mine = stats[learnerId];

        var ranked = people.Select(p => (p.Id, p.FullName, stats[p.Id].Points)).OrderByDescending(p => p.Points).ThenBy(p => p.FullName)
            .Select(p => new LeaderboardRow(1 + stats.Values.Count(s => s.Points > p.Points), p.FullName, p.Points, p.Id == learnerId)).ToList();
        var board = ranked.Take(10).ToList();
        if (!board.Any(r => r.IsMe)) board.Add(ranked.First(r => r.IsMe));

        var (today, offset) = LocalDay();
        var days = await db.LearningActivities.AsNoTracking()
            .Where(a => a.LearnerId == learnerId).Select(a => a.OccurredAt.AddMinutes(offset).Date).Distinct().ToListAsync(ct);
        var dates = days.Select(DateOnly.FromDateTime).Order().ToList();
        var topics = await db.LearnerTopicProgress.CountAsync(p => p.LearnerId == learnerId && p.IsCompleted, ct);
        var mastered = await db.ReviewItems.CountAsync(r => r.LearnerId == learnerId && r.IsMastered, ct);
        var perfect = await db.ExamAttempts.CountAsync(a => a.LearnerId == learnerId && a.Score == 100, ct);
        var correct = mine.Practice + mine.ExamCorrect;
        var longest = LongestStreak(dates);

        return new AchievementsViewModel
        {
            Points = mine.Points,
            StreakDays = ProgressMath.StreakDays(dates, today),
            Sources =
            [
                new("Câu luyện tập trả lời đúng", mine.Practice, PracticePoint, mine.Practice * PracticePoint),
                new("Câu thi trả lời đúng", mine.ExamCorrect, ExamPoint, mine.ExamCorrect * ExamPoint),
                new("Đề thi đã đạt", mine.ExamsPassed, PassedExamPoint, mine.ExamsPassed * PassedExamPoint),
                new("Bài học đã xong", mine.Lessons, LessonPoint, mine.Lessons * LessonPoint),
                new("Bài thực hành từ 50% điểm", mine.Practicals, PracticalPoint, mine.Practicals * PracticalPoint)
            ],
            Badges =
            [
                new("Khởi động", "Trả lời đúng 10 câu hỏi khác nhau", "target", correct, 10),
                new("Trăm câu đúng", "Trả lời đúng 100 câu hỏi khác nhau", "check", correct, 100),
                new("Ba ngày liền", "Học 3 ngày liên tiếp", "calendar", longest, 3),
                new("Trọn một tuần", "Học 7 ngày liên tiếp", "zap", longest, 7),
                new("Bền bỉ", "Học 30 ngày liên tiếp", "activity", longest, 30),
                new("Vượt vũ môn", "Đạt đề thi đầu tiên", "clipboard", mine.ExamsPassed, 1),
                new("Năm đề đạt", "Đạt 5 đề thi khác nhau", "trophy", mine.ExamsPassed, 5),
                new("Điểm tuyệt đối", "Một bài thi đạt 100%", "sun", perfect, 1),
                new("Mọt sách", "Học xong 10 bài học", "book", mine.Lessons, 10),
                new("Tay nghề", "5 bài thực hành từ 50% điểm", "file", mine.Practicals, 5),
                new("Nắm chắc chủ đề", "Hoàn thành 5 chủ đề", "layers", topics, 5),
                new("Sửa sai", "Thuộc lại 10 câu từng làm sai", "history", mastered, 10)
            ],
            Leaderboard = board
        };
    }

    private async Task<Dictionary<string, Stats>> GetStatsAsync(List<string> ids, CancellationToken ct)
    {
        var correct = await db.LearningActivities.AsNoTracking()
            .Where(a => ids.Contains(a.LearnerId) && a.IsCorrect == true && a.QuestionId != null)
            .GroupBy(a => new { a.LearnerId, a.Source })
            .Select(g => new { g.Key.LearnerId, g.Key.Source, Count = g.Select(a => a.QuestionId).Distinct().Count() }).ToListAsync(ct);
        var passed = await db.ExamAttempts.AsNoTracking().Where(a => ids.Contains(a.LearnerId) && a.IsPassed == true)
            .GroupBy(a => a.LearnerId).Select(g => new { g.Key, Count = g.Select(a => a.ExamId).Distinct().Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var lessons = await db.LessonProgress.AsNoTracking().Where(p => ids.Contains(p.LearnerId) && p.CompletedAt != null)
            .GroupBy(p => p.LearnerId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var practicals = await db.PracticalSubmissions.AsNoTracking()
            .Where(s => ids.Contains(s.LearnerId) && s.Status == SubmissionStatus.Graded && s.TotalScore * 2 >= s.PracticalExercise.MaxScore)
            .GroupBy(s => s.LearnerId).Select(g => new { g.Key, Count = g.Select(s => s.PracticalExerciseId).Distinct().Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        int Correct(string id, LearningActivitySource source) => correct.FirstOrDefault(c => c.LearnerId == id && c.Source == source)?.Count ?? 0;
        return ids.ToDictionary(id => id, id => new Stats(Correct(id, LearningActivitySource.Practice), Correct(id, LearningActivitySource.Exam),
            passed.GetValueOrDefault(id), lessons.GetValueOrDefault(id), practicals.GetValueOrDefault(id)));
    }

    private (DateOnly Today, double OffsetMinutes) LocalDay()
    {
        var now = clock.GetLocalNow();
        return (DateOnly.FromDateTime(now.DateTime), now.Offset.TotalMinutes);
    }

    private static int LongestStreak(List<DateOnly> days)
    {
        int best = 0, run = 0;
        for (var i = 0; i < days.Count; i++)
        {
            run = i > 0 && days[i].DayNumber == days[i - 1].DayNumber + 1 ? run + 1 : 1;
            best = Math.Max(best, run);
        }
        return best;
    }
}
