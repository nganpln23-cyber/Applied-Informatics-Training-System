using System.Net;
using System.Text.Json;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M10 - Làm bài thi có giờ, chấm tự động, lịch sử (ExaminationController, ExaminationService, GradingService).</summary>
[Trait("Module", "M10")]
public class M10_ExamTakingTests(AppFixture app) : TestBase(app)
{

    /// <summary>A learner of L01 created for the test (E01 is published for L01).</summary>
    private async Task<(string Name, AppClient Client)> LearnerAsync()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        return (name, await As(name));
    }

    /// <summary>A published exam made of the given questions (manual selection) for a new class with the given learners.</summary>
    private async Task<int> ManualExamAsync(int[] questionIds, decimal passScore, params string[] learners)
    {
        var classId = await NewClassAsync(TestData.Gv01, false, learners);
        return await Db(async db =>
        {
            var e = new Exam
            {
                Title = Unique("Đề thủ công "), DurationMinutes = 15, QuestionCount = questionIds.Length, PassScore = passScore,
                SelectionMode = ExamSelectionMode.Manual, CreatedById = TestData.Id(TestData.Gv01), Status = ExamStatus.Published, IsPublished = true,
                ShuffleOptions = false, ShuffleQuestions = false
            };
            for (var i = 0; i < questionIds.Length; i++) e.Questions.Add(new ExamQuestion { QuestionId = questionIds[i], DisplayOrder = i + 1 });
            e.Classes.Add(new ExamClass { ClassId = classId, AssignedById = TestData.Id(TestData.Admin) });
            db.Exams.Add(e);
            await db.SaveChangesAsync();
            return e.ExamId;
        });
    }

    private static async Task<JsonElement> SaveJsonAsync(AppClient c, int attemptId, Dictionary<int, int[]> answers)
    {
        var r = await ExamHelpers.SaveAsync(c, attemptId, answers);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return JsonDocument.Parse(await r.BodyAsync()).RootElement;
    }

    private Task<int> SavedAnswerCountAsync(int attemptId) =>
        Db(db => db.AttemptAnswers.CountAsync(a => a.AttemptQuestion!.AttemptId == attemptId));

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_001_StartCreatesAttemptSnapshot()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var qs = await Db(db => db.AttemptQuestions.Where(q => q.AttemptId == id).Include(q => q.Options).AsNoTracking().ToListAsync());
        Assert.Equal(10, qs.Count);
        Assert.Equal(Enumerable.Range(1, 10), qs.Select(q => q.DisplayOrder).OrderBy(x => x));
        Assert.Equal(10, qs.Select(q => q.QuestionId).Distinct().Count());
        Assert.Equal(4, qs.Count(q => q.TopicId == TestData.CD01));
        Assert.Equal(3, qs.Count(q => q.TopicId == TestData.CD02));
        Assert.Equal(3, qs.Count(q => q.TopicId == TestData.CD03));
        Assert.All(qs, q => Assert.NotEmpty(q.Options));
        Assert.Equal(ExamAttemptStatus.InProgress, (await ExamHelpers.AttemptAsync(App, id)).Status);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXM_002_QuestionsAndOptionsShuffled()
    {
        var orders = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            var (_, hv) = await LearnerAsync();
            var id = await ExamHelpers.StartAsync(hv, TestData.E01);
            var qs = await Db(db => db.AttemptQuestions.Where(q => q.AttemptId == id).Include(q => q.Options).OrderBy(q => q.DisplayOrder).ToListAsync());
            Assert.Equal(4, qs.Count(q => q.TopicId == TestData.CD01));
            Assert.Equal(3, qs.Count(q => q.TopicId == TestData.CD02));
            orders.Add(string.Join(",", qs.Select(q => q.QuestionId + ":" + string.Join("", q.Options.OrderBy(o => o.DisplayOrder).Select(o => o.SourceOptionId % 10)))));
        }
        Assert.True(orders.Distinct().Count() > 1, "all learners got the same questions in the same order");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_003_ConcurrentStartCreatesOneAttempt()
    {
        var (name, hv) = await LearnerAsync();
        var token = await hv.TokenAsync($"/Examination/Details/{TestData.E01}");
        HttpRequestMessage Req() => new(HttpMethod.Post, $"/Examination/Start/{TestData.E01}")
        { Content = new FormUrlEncodedContent([new("__RequestVerificationToken", token)]) };
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => hv.Http.SendAsync(Req())));
        var learnerId = await UserIdAsync(name);
        Assert.Equal(1, await Db(db => db.ExamAttempts.CountAsync(a => a.LearnerId == learnerId && a.ExamId == TestData.E01
                                                                        && a.Status == ExamAttemptStatus.InProgress)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_004_ServerDecidesTime()
    {
        using var clock = Clock.Use();
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var started = await ExamHelpers.AttemptAsync(App, id);
        // the deadline is StartedAt + duration, stored on the server; the browser's clock / JS variables are never sent
        Assert.Equal(started.StartedAt.AddMinutes(15), started.ExpiresAt, TimeSpan.FromSeconds(2));
        Assert.True((await SaveJsonAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 1, 1))).GetProperty("ok").GetBoolean());
        var saved = await SavedAnswerCountAsync(id);   // 1 row, or 2 when the first question has two correct options
        Assert.InRange(saved, 1, 2);
        // 2) minute 16 by the server clock
        Clock.Advance(TimeSpan.FromMinutes(16));
        var r = await SaveJsonAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 10));
        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.Equal(saved, await SavedAnswerCountAsync(id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_005_AutoSubmitWhenTimeIsUp()
    {
        using var clock = Clock.Use();
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        Assert.True((await SaveJsonAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 4, 4))).GetProperty("ok").GetBoolean());
        // 1) time passes the deadline; the server job (ExamExpiryBackgroundService) submits expired attempts
        Clock.Advance(TimeSpan.FromMinutes(16));
        await App.WithScopeAsync(sp => sp.GetRequiredService<IExaminationService>().AutoSubmitExpiredAsync());
        var after = await ExamHelpers.AttemptAsync(App, id);
        Assert.Equal(ExamAttemptStatus.AutoSubmitted, after.Status);
        Assert.Equal(4, after.CorrectCount);   // the 4 saved answers are graded
        Assert.Equal(10, after.TotalQuestions); // the 6 others count as wrong
        Assert.Equal(40m, after.Score);
        Assert.Equal(after.ExpiresAt, after.SubmittedAt!.Value, TimeSpan.FromSeconds(1));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_006_AnswersAfterSubmitRejected()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAndSubmitAsync(App, hv, TestData.E01, 6);
        var before = await ExamHelpers.AttemptAsync(App, id);
        var saved = await SavedAnswerCountAsync(id);
        var r = await SaveJsonAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 10));
        Assert.False(r.GetProperty("ok").GetBoolean());
        await ExamHelpers.SubmitAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 10));
        var after = await ExamHelpers.AttemptAsync(App, id);
        Assert.Equal(before.Score, after.Score);
        Assert.Equal(60m, after.Score);
        Assert.Equal(saved, await SavedAnswerCountAsync(id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_007_AutoSaveSurvivesReopen()
    {
        var (name, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var answers = await ExamHelpers.AnswersAsync(App, id, 2, 3);
        Assert.True((await SaveJsonAsync(hv, id, answers)).GetProperty("ok").GetBoolean());
        // "close the browser": a new session of the same learner
        var again = await As(name);
        var doc = AppClient.Parse(await again.GetHtmlAsync($"/Examination/Take/{id}"));
        foreach (var (aq, options) in answers)
            foreach (var o in options)
                Assert.NotNull(doc.QuerySelector($"input[name='aq-{aq}'][value='{o}'][checked]"));
        var remaining = int.Parse(doc.QuerySelector("#exam")!.GetAttribute("data-remaining")!);
        Assert.InRange(remaining, 15 * 60 - 120, 15 * 60);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_008_DoubleSubmitGradedOnce()
    {
        var (name, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var answers = await ExamHelpers.AnswersAsync(App, id, 7);
        var token = await hv.TokenAsync($"/Examination/Take/{id}");
        var json = JsonSerializer.Serialize(answers.ToDictionary(x => x.Key.ToString(), x => x.Value));
        HttpRequestMessage Req() => new(HttpMethod.Post, $"/Examination/Submit/{id}")
        { Content = new FormUrlEncodedContent([new("answersJson", json), new("__RequestVerificationToken", token)]) };
        await Task.WhenAll(hv.Http.SendAsync(Req()), hv.Http.SendAsync(Req()), hv.Http.SendAsync(Req()));
        var a = await ExamHelpers.AttemptAsync(App, id);
        Assert.Equal(70m, a.Score);
        Assert.Equal(ExamAttemptStatus.Submitted, a.Status);
        var learnerId = await UserIdAsync(name);
        Assert.Equal(10, await Db(db => db.LearningActivities.CountAsync(x => x.LearnerId == learnerId && x.Source == LearningActivitySource.Exam)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_009_SingleChoiceScore()
    {
        var single = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD01 && q.IsPublished && q.QuestionType == QuestionType.SingleChoice)
            .OrderBy(q => q.QuestionId).Take(10).Select(q => q.QuestionId).ToArrayAsync());
        var learner = await NewUserAsync();
        var exam = await ManualExamAsync(single, 50, learner);
        var hv = await As(learner);
        var id = await ExamHelpers.StartAndSubmitAsync(App, hv, exam, 7);
        var a = await ExamHelpers.AttemptAsync(App, id);
        Assert.Equal(7, a.CorrectCount);
        Assert.Equal(70m, a.Score);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_010_MultipleChoiceExactMatch()
    {
        var scores = new List<decimal?>();
        foreach (var pick in new[] { new[] { 0, 2 }, [0], [0, 1, 2] })
        {
            var learner = await NewUserAsync();
            var exam = await ManualExamAsync([TestData.MultiQuestion], 50, learner);
            var hv = await As(learner);
            var id = await ExamHelpers.StartAsync(hv, exam);
            var options = await Db(db => db.AttemptQuestionOptions.Where(o => o.AttemptQuestion!.AttemptId == id).ToListAsync());
            var aq = options[0].AttemptQuestionId;
            var chosen = pick.Select(i => options.First(o => o.SourceOptionId == TestData.MultiQuestionOptions[i]).AttemptQuestionOptionId).ToArray();
            await ExamHelpers.SubmitAsync(hv, id, new() { [aq] = chosen }, $"/Examination/Take/{id}");
            scores.Add((await ExamHelpers.AttemptAsync(App, id)).Score);
        }
        Assert.Equal([100m, 0m, 0m], scores);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_011_OptionOfAnotherQuestionRejected()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var key = await ExamHelpers.KeyAsync(App, id);
        var first = key.Keys.First();
        var foreign = key.Values.Skip(1).First().Correct[0];
        var r = await SaveJsonAsync(hv, id, new() { [first] = [foreign] });
        Assert.Equal(0, await Db(db => db.AttemptAnswers.CountAsync(a => a.AttemptQuestionId == first)));
        Assert.False(r.GetProperty("ok").GetBoolean(), "the server answered ok for an option of another question");
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXM_012_PassBoundary()
    {
        var single = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD03 && q.IsPublished && q.QuestionType == QuestionType.SingleChoice)
            .OrderBy(q => q.QuestionId).Take(10).Select(q => q.QuestionId).ToArrayAsync());
        var l1 = await NewUserAsync();
        var l2 = await NewUserAsync();
        var exam = await ManualExamAsync(single, 50, l1, l2); // 50 % = 5.0 / 10
        var below = await ExamHelpers.StartAndSubmitAsync(App, await As(l1), exam, 4);
        var equal = await ExamHelpers.StartAndSubmitAsync(App, await As(l2), exam, 5);
        Assert.False((await ExamHelpers.AttemptAsync(App, below)).IsPassed);
        Assert.True((await ExamHelpers.AttemptAsync(App, equal)).IsPassed);
        // 4.9 / 10 (49 %) below a pass score of 5.0 (50 %)
        var grading = new AppliedInformaticsTraining.Web.Services.Implementations.GradingService();
        Assert.False(grading.CalculateScore(49, 100, 50).IsPassed);
        Assert.True(grading.CalculateScore(50, 100, 50).IsPassed);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_013_ReviewAfterSubmit()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAndSubmitAsync(App, hv, TestData.E01, 5);
        var html = await hv.GetHtmlAsync($"/Examination/Result/{id}");
        var text = Text(html);
        var qs = await Db(db => db.AttemptQuestions.Where(q => q.AttemptId == id).ToListAsync());
        foreach (var q in qs)
        {
            Assert.Contains(q.Content, text);
            if (q.Explanation is not null) Assert.Contains(q.Explanation, text);
        }
        Assert.Contains("50", text);
        Assert.Matches("(?i)(đúng|sai)", text);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_014_NoAnswerFlagsWhileTaking()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var html = await hv.GetHtmlAsync($"/Examination/Take/{id}");
        Assert.DoesNotContain("IsCorrect", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data-correct", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Giải thích câu", html);
        var save = await ExamHelpers.SaveAsync(hv, id, await ExamHelpers.AnswersAsync(App, id, 1, 1));
        Assert.DoesNotContain("correct", await save.BodyAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_015_HistoryUnchangedWhenBankEdited()
    {
        var q = await Db(async db =>
        {
            var x = new Question
            {
                TopicId = TestData.CD02, Content = Unique("Câu gốc Q1 "), Explanation = "Giải thích gốc", Difficulty = QuestionDifficulty.Easy,
                QuestionType = QuestionType.SingleChoice, IsPublished = true, CreatedById = TestData.Id(TestData.Gv01)
            };
            x.AnswerOptions.Add(new AnswerOption { Content = "Đáp án gốc đúng", IsCorrect = true, DisplayOrder = 1 });
            x.AnswerOptions.Add(new AnswerOption { Content = "Đáp án gốc sai", DisplayOrder = 2 });
            db.Questions.Add(x);
            await db.SaveChangesAsync();
            return x;
        });
        var learner = await NewUserAsync();
        var exam = await ManualExamAsync([q.QuestionId], 50, learner);
        var hv = await As(learner);
        var id = await ExamHelpers.StartAndSubmitAsync(App, hv, exam, 1);
        var scoreBefore = (await ExamHelpers.AttemptAsync(App, id)).Score;
        // edit the bank question through the instructor form: new content, correct answer switched
        var gv = await As(TestData.Gv01);
        var fields = M06_QuestionBankTests.QuestionFields(TestData.CD02, "Nội dung Q1 đã sửa", "SingleChoice", "Easy",
            [("Đáp án mới A", false), ("Đáp án mới B", true)]);
        fields.Add(("QuestionId", q.QuestionId));
        await gv.PostMultipartAsync($"/Instructor/Questions/Edit/{q.QuestionId}", TestFiles.Form([.. fields]), $"/Instructor/Questions/Edit/{q.QuestionId}");
        Assert.Equal("Nội dung Q1 đã sửa", await Db(db => db.Questions.Where(x => x.QuestionId == q.QuestionId).Select(x => x.Content).FirstAsync()));
        var review = Text(await hv.GetHtmlAsync($"/Examination/Result/{id}"));
        Assert.Contains(q.Content, review);
        Assert.Contains("Đáp án gốc đúng", review);
        Assert.DoesNotContain("Nội dung Q1 đã sửa", review);
        Assert.Equal(scoreBefore, (await ExamHelpers.AttemptAsync(App, id)).Score);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXM_016_WhoCanSeeAResult()
    {
        var id = await ExamHelpers.StartAndSubmitAsync(App, await As(TestData.Hv01), TestData.E01, 5);
        AssertBlocked(await (await As(TestData.Hv02)).GetAsync($"/Examination/Result/{id}"));
        await AssertOkAsync(await (await As(TestData.Gv01)).GetAsync($"/Instructor/Exams/Attempt/{id}"));
        var gv03 = await (await As(TestData.Gv03)).GetAsync($"/Instructor/Exams/Attempt/{id}");
        Assert.True(gv03.IsBlocked() || (int)gv03.StatusCode is >= 300 and < 400, $"gv03 opened the attempt: {(int)gv03.StatusCode}");
        Assert.DoesNotContain("hv01", await gv03.BodyAsync());
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXM_017_AttemptHistory()
    {
        var learner = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, learner);
        var hv = await As(learner);
        for (var i = 0; i < 16; i++) await ExamHelpers.StartAndSubmitAsync(App, hv, TestData.E01, i % 10); // page size is 15
        var doc = AppClient.Parse(await hv.GetHtmlAsync("/Examination/History"));
        var text = Text(doc.DocumentElement.OuterHtml);
        Assert.Contains("E01 Kiểm tra tin học văn phòng", text);
        Assert.Matches("\\d{2} \\S+ \\d{4} \\d{2}:\\d{2}", text); // start time (dd MMM yyyy HH:mm)
        Assert.Contains("%", text);                                      // score
        Assert.Contains("pagination", doc.DocumentElement.OuterHtml); // 16 attempts -> 2 pages
        var page2 = await hv.GetHtmlAsync("/Examination/History?Page=2");
        Assert.NotEqual(Text(doc.DocumentElement.OuterHtml), Text(page2));
        var filtered = Text(await hv.GetHtmlAsync($"/Examination/History?ExamId={TestData.E01}&Status=Submitted"));
        Assert.Contains("E01", filtered);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXM_018_ReconnectKeepsAnswersAndIsLogged()
    {
        var (_, hv) = await LearnerAsync();
        var id = await ExamHelpers.StartAsync(hv, TestData.E01);
        var answers = await ExamHelpers.AnswersAsync(App, id, 3, 3);
        Assert.True((await SaveJsonAsync(hv, id, answers)).GetProperty("ok").GetBoolean());
        // offline 30 s: no request reaches the server; on reconnection exam.js reports it and saves again ('online' event)
        await hv.PostJsonAsync("/Examination/Reconnected", new { attemptId = id, offlineSeconds = 30 }, tokenFrom: "/Examination/History");
        Assert.True((await SaveJsonAsync(hv, id, answers)).GetProperty("ok").GetBoolean());
        Assert.Equal(3, await Db(db => db.AttemptAnswers.Where(a => a.AttemptQuestion!.AttemptId == id).Select(a => a.AttemptQuestionId).Distinct().CountAsync()));
        var logged = await Db(db => db.AuditLogs.AnyAsync(l => l.Target!.Contains($"#{id}") &&
                                                              (l.Action.Contains("connect") || l.Action.Contains("kết nối"))));
        Assert.True(logged, "no reconnection event in the log");
    }
}
