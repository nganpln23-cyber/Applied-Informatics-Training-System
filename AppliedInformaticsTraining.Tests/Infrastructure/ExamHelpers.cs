using System.Text.Json;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Drives the learner exam screens (Examination/Start, Take, Save, Submit) the way exam.js does.</summary>
public static class ExamHelpers
{
    /// <summary>POST /Examination/Start/{examId}; returns the attempt id from the redirect to Take.</summary>
    public static async Task<int> StartAsync(AppClient c, int examId)
    {
        var r = await c.PostFormAsync($"/Examination/Start/{examId}", tokenFrom: $"/Examination/Details/{examId}");
        var loc = r.Location() ?? "";
        if (!loc.Contains("/Examination/Take/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Start failed: {(int)r.StatusCode} {loc} {ClientFlowExtensions.Flash(await c.FollowAsync(r))}");
        return int.Parse(loc[(loc.LastIndexOf('/') + 1)..]);
    }

    /// <summary>attemptQuestionId -> (correct option ids, wrong option ids) read from the attempt snapshot.</summary>
    public static Task<Dictionary<int, (int[] Correct, int[] Wrong)>> KeyAsync(AppFixture app, int attemptId) =>
        app.DbAsync(async db => (await db.Set<AttemptQuestion>().Where(q => q.AttemptId == attemptId).Include(q => q.Options)
                .OrderBy(q => q.DisplayOrder).ToListAsync())
            .ToDictionary(q => q.AttemptQuestionId, q => (
                q.Options.Where(o => o.IsCorrect).Select(o => o.AttemptQuestionOptionId).ToArray(),
                q.Options.Where(o => !o.IsCorrect).Select(o => o.AttemptQuestionOptionId).ToArray())));

    /// <summary>Answers: the first <paramref name="correctCount"/> questions right, the rest wrong.</summary>
    public static async Task<Dictionary<int, int[]>> AnswersAsync(AppFixture app, int attemptId, int correctCount, int? answerCount = null)
    {
        var key = await KeyAsync(app, attemptId);
        var answers = new Dictionary<int, int[]>();
        var i = 0;
        foreach (var (aq, (correct, wrong)) in key)
        {
            if (answerCount is not null && i >= answerCount) break;
            answers[aq] = i < correctCount ? correct : [wrong[0]];
            i++;
        }
        return answers;
    }

    public static Task<HttpResponseMessage> SaveAsync(AppClient c, int attemptId, Dictionary<int, int[]> answers) =>
        c.PostJsonAsync("/Examination/Save", new { attemptId, answers }, tokenFrom: "/Examination/History");

    public static Task<HttpResponseMessage> SubmitAsync(AppClient c, int attemptId, Dictionary<int, int[]> answers, string? tokenFrom = null) =>
        c.PostFormAsync($"/Examination/Submit/{attemptId}",
            new Dictionary<string, string> { ["answersJson"] = JsonSerializer.Serialize(answers.ToDictionary(x => x.Key.ToString(), x => x.Value)) },
            tokenFrom: tokenFrom ?? "/Examination/History");

    /// <summary>Starts the exam, answers <paramref name="correctCount"/> questions right and submits. Returns the attempt id.</summary>
    public static async Task<int> StartAndSubmitAsync(AppFixture app, AppClient c, int examId, int correctCount = 5)
    {
        var id = await StartAsync(c, examId);
        var r = await SubmitAsync(c, id, await AnswersAsync(app, id, correctCount), $"/Examination/Take/{id}");
        if (!(r.Location() ?? "").Contains("/Examination/Result/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Submit failed: {(int)r.StatusCode} {r.Location()}");
        return id;
    }

    public static Task<ExamAttempt> AttemptAsync(AppFixture app, int attemptId) =>
        app.DbAsync(db => db.ExamAttempts.AsNoTracking().FirstAsync(a => a.AttemptId == attemptId));
}
