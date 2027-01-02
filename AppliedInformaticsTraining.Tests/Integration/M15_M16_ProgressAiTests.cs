using System.Diagnostics;
using System.Text.Json;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M15 - Tiến độ và thống kê (Learner dashboard, Progress, Instructor Analytics, ProgressService).</summary>
[Trait("Module", "M15")]
public class M15_ProgressTests(AppFixture app) : TestBase(app)
{
    /// <summary>A new learner of L01 answers <paramref name="total"/> CD01 questions through Practice/Check, <paramref name="correct"/> of them right.</summary>
    private async Task<(string Name, string Id, AppClient Client)> PracticeAsync(int total, int correct, int topicId = 0)
    {
        topicId = topicId == 0 ? TestData.CD01 : topicId;
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        var hv = await As(name);
        var key = await Db(async db => (await db.Questions.Where(q => q.TopicId == topicId && q.IsPublished).Include(q => q.AnswerOptions)
            .OrderBy(q => q.QuestionId).Take(total).ToListAsync())
            .Select(q => (q.QuestionId, Correct: q.AnswerOptions.Where(o => o.IsCorrect).Select(o => o.OptionId).ToArray(),
                Wrong: q.AnswerOptions.Where(o => !o.IsCorrect).Select(o => o.OptionId).Take(1).ToArray())).ToList());
        for (var i = 0; i < total; i++)
            await M07_PracticeTests.CheckAsync(hv, key[i].QuestionId, i < correct ? key[i].Correct : key[i].Wrong, topicId);
        return (name, await UserIdAsync(name), hv);
    }

    private Task<LearnerTopicProgress?> ProgressAsync(string learnerId, int topicId) =>
        Db(db => db.LearnerTopicProgress.AsNoTracking().FirstOrDefaultAsync(p => p.LearnerId == learnerId && p.TopicId == topicId));

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_001_LearnerDashboard()
    {
        var (_, _, hv) = await PracticeAsync(10, 8);
        var text = Text(await hv.GetHtmlAsync("/Learner"));
        foreach (var label in new[] { "Chủ đề đã hoàn thành", "Độ chính xác theo chủ đề", "Hoạt động gần đây", "Bài thực hành", "Word" })
            Assert.Contains(label, text);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PROG_002_AccuracyPerTopic()
    {
        var (_, id, hv) = await PracticeAsync(10, 7);
        var p = await ProgressAsync(id, TestData.CD01);
        Assert.NotNull(p);
        Assert.Equal(10, p!.AnsweredCount);
        Assert.Equal(7, p.CorrectCount);
        Assert.Equal(70, p.Accuracy, 1);
        Assert.Contains("70", Text(await hv.GetHtmlAsync("/Progress")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_003_CompletionThreshold()
    {
        // Threshold X = Progress:CompletionAccuracy (80 %), at least 10 answers. 100 answers make 79 % and 80 % possible.
        async Task<bool> CompletedWithAsync(int correct)
        {
            var name = await NewUserAsync();
            var id = await UserIdAsync(name);
            var qs = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD01 && q.IsPublished).Select(q => q.QuestionId).ToListAsync());
            var results = Enumerable.Range(0, 100).Select(i => new QuestionResultInput(qs[i % qs.Count], i < correct, 10)).ToList();
            await App.WithScopeAsync(sp => sp.GetRequiredService<IProgressService>().RecordQuestionResultsAsync(id, LearningActivitySource.Practice, results));
            return (await ProgressAsync(id, TestData.CD01))!.IsCompleted;
        }
        Assert.False(await CompletedWithAsync(79));
        Assert.True(await CompletedWithAsync(80));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PROG_004_OwnDataOnly()
    {
        var (_, _, hv) = await PracticeAsync(10, 9);
        var (_, otherId, _) = await PracticeAsync(10, 2, TestData.CD02);
        var own = Text(await hv.GetHtmlAsync("/Progress"));
        foreach (var url in new[] { $"/Progress?learnerId={otherId}", $"/Progress/Index/{otherId}", $"/Learner?learnerId={otherId}", $"/Progress/Activity?learnerId={otherId}" })
        {
            var r = await hv.GetAsync(url);
            if (!r.IsSuccessStatusCode) continue;
            var page = Text(await r.Content.ReadAsStringAsync());
            Assert.DoesNotContain("20%", page);  // the other learner's 2/10 on PowerPoint
        }
        Assert.DoesNotContain("20%", own);
        AssertBlocked(await hv.GetAsync("/Instructor/Analytics"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_005_InstructorClassStatistics()
    {
        await PracticeAsync(10, 6);
        var gv = await As(TestData.Gv01);
        var text = Text(await gv.GetHtmlAsync($"/Instructor/Analytics?ClassId={TestData.L01}"));
        foreach (var label in new[] { "Tỉ lệ đạt bài thi", "Độ chính xác trung bình", "Mức độ thành thạo", "Thời gian TB", "giây/câu" })
            Assert.Contains(label, text);
        var from = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");
        var to = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
        var filtered = Text(await gv.GetHtmlAsync($"/Instructor/Analytics?ClassId={TestData.L01}&ModuleId={TestData.MH01}&TopicId={TestData.CD01}&From={from}&To={to}"));
        Assert.Contains("Word", filtered);
        Assert.DoesNotContain("Excel", AppClient.Parse(await gv.GetHtmlAsync(
            $"/Instructor/Analytics?ClassId={TestData.L01}&TopicId={TestData.CD01}")).QuerySelector("table tbody")?.TextContent ?? "");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PROG_006_OtherClassStatistics()
    {
        var hv03 = await As(TestData.Hv03);
        await M07_PracticeTests.CheckAsync(hv03, await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD01 && q.IsPublished).Select(q => q.QuestionId).FirstAsync()),
            [0], TestData.CD01);
        var gv = await As(TestData.Gv01);
        var html = await gv.GetHtmlAsync($"/Instructor/Analytics?ClassId={TestData.L02}");
        Assert.DoesNotContain("hv03", html);
        var doc = AppClient.Parse(html);
        Assert.Null(doc.QuerySelector($"select[name='ClassId'] option[value='{TestData.L02}']"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_007_OneProgressRowPerTopic()
    {
        var (_, id, hv) = await PracticeAsync(5, 3);
        var qs = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD01 && q.IsPublished).Select(q => q.QuestionId).Take(5).ToListAsync());
        for (var round = 0; round < 3; round++)
            foreach (var q in qs) await M07_PracticeTests.CheckAsync(hv, q, [0], TestData.CD01);
        Assert.Equal(1, await Db(db => db.LearnerTopicProgress.CountAsync(p => p.LearnerId == id && p.TopicId == TestData.CD01)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_008_LearnerWithoutData()
    {
        var hv = await As(await NewUserAsync());
        foreach (var url in new[] { "/Learner", "/Progress", "/Progress/Activity", "/Progress/Recommended" })
        {
            var r = await hv.GetAsync(url);
            await AssertOkAsync(r);
            // The antiforgery token is random base64 text and can contain "NaN" by chance: compare the page without it.
            var html = AppClient.WithoutToken(await r.Content.ReadAsStringAsync());
            Assert.DoesNotContain("NaN", html);
            Assert.DoesNotContain("∞", html);
            Assert.DoesNotContain("Infinity", html);
        }
        Assert.Contains("empty-state", await hv.GetHtmlAsync("/Learner"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_009_ProgressSearchFilterPaging()
    {
        var hv = await NewUserAsync();
        var c = await As(hv);
        var total = await Db(db => db.Topics.CountAsync(t => t.IsActive && t.Module!.IsActive));
        var name = await Db(db => db.Topics.Where(t => t.TopicId == TestData.CD02).Select(t => t.Name).FirstAsync());
        async Task<List<string>> Names(string query) =>
            (await c.GetDocAsync("/Progress" + query)).QuerySelectorAll("tbody tr td.fw-semibold").Select(x => x.TextContent.Trim()).ToList();

        var (first, second) = (await Names(""), await Names("?Page=2"));
        Assert.True(total > 20, "the demo data has more than one page of topics");
        Assert.Equal(20, first.Count);
        Assert.NotEmpty(second);
        var found = await Names("?Search=" + Uri.EscapeDataString(name));
        Assert.Contains(found, n => n.Contains(name));
        Assert.True(found.Count < total);
        Assert.Equal(await Db(db => db.Topics.CountAsync(t => t.ModuleId == TestData.MH02 && t.IsActive)), (await Names($"?ModuleId={TestData.MH02}")).Count);
        Assert.Empty(await Names("?Status=Completed"));
        Assert.Contains("Không có chủ đề phù hợp", await c.GetHtmlAsync("/Progress?Search=khong-co-chu-de-nay").ContinueWith(t => Text(t.Result)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_010_ActivityAndHistoryKeywordSearch()
    {
        var hv = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, hv);
        var c = await As(hv);
        var attempt = await ExamHelpers.StartAndSubmitAsync(App, c, TestData.E01, 5);
        var (content, title) = await Db(async db => (
            await db.AttemptQuestions.Where(q => q.AttemptId == attempt).OrderBy(q => q.DisplayOrder).Select(q => q.Content).FirstAsync(),
            await db.Exams.Where(e => e.ExamId == TestData.E01).Select(e => e.Title).FirstAsync()));

        async Task<int> Rows(string url) => (await c.GetDocAsync(url)).QuerySelectorAll("tbody tr").Count(r => r.QuerySelector(".empty-state") is null);
        Assert.Equal(1, await Rows("/Progress/Activity?Search=" + Uri.EscapeDataString(content)));
        Assert.Equal(0, await Rows("/Progress/Activity?Search=khong-co-cau-nay"));
        Assert.Equal(1, await Rows("/Examination/History?Search=" + Uri.EscapeDataString(title)));
        Assert.Equal(0, await Rows("/Examination/History?Search=khong-co-de-nay"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_011_TimePerQuestionInExams()
    {
        using var _ = Clock.Use();
        var hv = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, hv);
        var c = await As(hv);
        var attempt = await ExamHelpers.StartAsync(c, TestData.E01);
        var ids = (await ExamHelpers.KeyAsync(App, attempt)).Keys.ToList();
        Clock.Advance(TimeSpan.FromSeconds(60));
        Task Save(Dictionary<int, int> times) => c.PostJsonAsync("/Examination/Save", new { attemptId = attempt, answers = new Dictionary<int, int[]>(), times }, tokenFrom: "/Examination/History");
        Task<int> Spent(int aq) => Db(db => db.AttemptQuestions.Where(q => q.AttemptQuestionId == aq).Select(q => q.TimeSpentSeconds).FirstAsync());

        await Save(new() { [ids[0]] = 20, [ids[1]] = 10 });
        await Save(new() { [ids[0]] = 5, [ids[1]] = 99999 }); // never goes down; the total cannot pass the time since the start
        Assert.Equal(20, await Spent(ids[0]));
        Assert.InRange(await Spent(ids[1]), 40, 50);

        await ExamHelpers.SubmitAsync(c, attempt, await ExamHelpers.AnswersAsync(App, attempt, 3), $"/Examination/Take/{attempt}");
        var durations = await Db(db => db.LearningActivities.Where(a => a.SourceRefId == attempt && a.Source == LearningActivitySource.Exam).Select(a => a.DurationSeconds).ToListAsync());
        Assert.Contains(20, durations);
        Assert.Contains(null, durations); // not seen on screen: unknown, not zero
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PROG_012_PassRatePerClassAndModuleAndHeatMap()
    {
        var (good, bad) = (await NewUserAsync(), await NewUserAsync());
        var classId = await NewClassAsync(TestData.Gv01, false, good, bad);
        await Db(async db =>
        {
            db.ExamClasses.Add(new ExamClass { ExamId = TestData.E01, ClassId = classId, AssignedById = TestData.Id(TestData.Admin) });
            return await db.SaveChangesAsync();
        });
        await ExamHelpers.StartAndSubmitAsync(App, await As(good), TestData.E01, 10);
        await ExamHelpers.StartAndSubmitAsync(App, await As(bad), TestData.E01, 0);

        var doc = await (await As(TestData.Gv01)).GetDocAsync($"/Instructor/Analytics?ClassId={classId}");
        var module = await Db(db => db.Modules.Where(m => m.ModuleId == TestData.MH01).Select(m => m.Name).FirstAsync());
        var table = doc.QuerySelectorAll(".panel").Single(p => p.QuerySelector(".panel-title")?.TextContent == "Tỉ lệ đạt theo lớp và môn");
        var row = table.QuerySelectorAll("tbody tr").Single(r => r.Children[1].TextContent == module);
        Assert.Equal(["2", "1", "50%"], row.Children.Skip(2).Select(x => x.TextContent));
        var map = doc.QuerySelectorAll(".heat-map tbody tr").ToList();
        Assert.Equal(2, map.Count);
        Assert.All(map.Single(r => r.TextContent.Contains(good)).QuerySelectorAll(".heat"), x => Assert.Equal("100%", x.TextContent));
        Assert.All(map.Single(r => r.TextContent.Contains(bad)).QuerySelectorAll(".heat"), x => Assert.Equal("0%", x.TextContent));
    }
}

/// <summary>M16 - AI hỗ trợ (AssistantController, AIService, AiQuestionDrafts). The provider is <see cref="FakeAiProvider"/>: no real call.</summary>
[Trait("Module", "M16")]
public class M16_AiTests(AppFixture app) : TestBase(app)
{
    private FakeAiProvider Ai => App.Factory.Ai;

    private async Task<(string Id, AppClient Client)> LearnerAsync()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        return (await UserIdAsync(name), await As(name));
    }

    private static async Task<JsonElement> AskAsync(AppClient c, string feature, int questionId, int[]? selected = null)
    {
        var r = await c.PostJsonAsync($"/Assistant/{feature}", new { questionId, selectedOptionIds = selected ?? [] }, tokenFrom: $"/Practice?topicId={TestData.CD01}");
        var body = await r.BodyAsync();
        Assert.True(r.IsSuccessStatusCode || (int)r.StatusCode == 400, $"{(int)r.StatusCode}: {Shorten(body)}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static string Message(JsonElement e) => string.Join(" ", e.EnumerateObject()
        .Where(p => p.Value.ValueKind == JsonValueKind.String).Select(p => p.Value.GetString()));

    private Task<Question> QuestionAsync(int index = 0) => Db(db => db.Questions.AsNoTracking().Include(q => q.AnswerOptions)
        .Where(q => q.TopicId == TestData.CD01 && q.IsPublished && q.QuestionType == QuestionType.SingleChoice).OrderBy(q => q.QuestionId).Skip(index).FirstAsync());

    private Task<List<AIUsageLog>> LogsAsync(string userId) =>
        Db(db => db.AIUsageLogs.AsNoTracking().Where(l => l.UserId == userId).OrderBy(l => l.LogId).ToListAsync());

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_001_NoApiKeyLeaked()
    {
        var root = Path.GetFullPath(Path.Combine(AppFixture.WebProjectDir(), ".."));
        var keyPattern = new System.Text.RegularExpressions.Regex(@"sk-ant-[A-Za-z0-9_\-]{20,}|AIza[0-9A-Za-z_\-]{30,}|sk-[A-Za-z0-9]{40,}");
        var files = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}") && !f.Contains("node_modules")
                        && new[] { ".cs", ".json", ".cshtml", ".js", ".md", ".config", ".yml" }.Contains(Path.GetExtension(f)));
        var hits = files.Where(f => keyPattern.IsMatch(File.ReadAllText(f))).ToList();
        Assert.Empty(hits);
        foreach (var settings in Directory.EnumerateFiles(AppFixture.WebProjectDir(), "appsettings*.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(settings), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.TryGetProperty("AI", out var ai))
                foreach (var p in ai.EnumerateObject().Where(p => p.Name.Contains("Key", StringComparison.OrdinalIgnoreCase)))
                    Assert.True(string.IsNullOrEmpty(p.Value.ToString()), $"{Path.GetFileName(settings)}: AI:{p.Name} is set");
        }
        // git history
        var git = Process.Start(new ProcessStartInfo("git", "log -p --all -G \"sk-ant-|AIza\" --format=%H") { WorkingDirectory = root, RedirectStandardOutput = true, UseShellExecute = false });
        var history = git is null ? "" : await git.StandardOutput.ReadToEndAsync();
        git?.WaitForExit();
        Assert.False(keyPattern.IsMatch(history), "a key-like value exists in the git history");
        // pages and AI responses
        var (_, hv) = await LearnerAsync();
        var practice = await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD01}");
        Assert.DoesNotContain("ApiKey", practice, StringComparison.OrdinalIgnoreCase);
        var reply = await AskAsync(hv, "Hint", (await QuestionAsync()).QuestionId);
        Assert.DoesNotContain("key", reply.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_002_HintWithoutAnswer()
    {
        Ai.Reset();
        var q = await QuestionAsync(1);
        var correct = q.AnswerOptions.First(o => o.IsCorrect).Content;
        var (_, hv) = await LearnerAsync();
        Assert.Contains("data-assistant=\"Hint\"", await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD01}"));
        var reply = await AskAsync(hv, "Hint", q.QuestionId);
        Assert.Contains("Gợi ý", Message(reply));
        Assert.Equal(1, Ai.Calls);
        Assert.DoesNotContain("[correct]", Ai.LastPrompt);
        Assert.DoesNotContain(correct, Message(reply));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AI_003_ExplainWrongAnswer()
    {
        Ai.Reset();
        try
        {
            Ai.Next = _ => AiCompletion.Ok("Giải thích: đáp án A đúng vì ...", 100, 50);
            var q = await QuestionAsync(2);
            var (_, hv) = await LearnerAsync();
            var wrong = q.AnswerOptions.First(o => !o.IsCorrect).OptionId;
            await M07_PracticeTests.CheckAsync(hv, q.QuestionId, [wrong]);
            var reply = await AskAsync(hv, "Explain", q.QuestionId, [wrong]);
            Assert.Contains("Giải thích: đáp án A đúng", Message(reply));
        }
        finally { Ai.Reset(); }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_004_ProviderErrorOrTimeout()
    {
        try
        {
            var (id, hv) = await LearnerAsync();
            foreach (var status in new[] { AiCompletionStatus.Unavailable, AiCompletionStatus.Timeout })
            {
                Ai.Next = _ => AiCompletion.Fail(status, status == AiCompletionStatus.Timeout ? "no answer within 60 s" : "HTTP 500");
                var reply = await AskAsync(hv, "Hint", (await QuestionAsync(3)).QuestionId);
                Assert.Contains(status == AiCompletionStatus.Timeout ? "quá lâu" : "tạm thời không khả dụng", Message(reply));
                await AssertOkAsync(await hv.GetAsync($"/Practice?topicId={TestData.CD01}"));
            }
            var logs = await LogsAsync(id);
            Assert.Equal(2, logs.Count);
            Assert.All(logs, l => Assert.NotEqual(AIRequestStatus.Success, l.Status));
            Assert.Contains(logs, l => l.ErrorMessage!.StartsWith("Unavailable"));
            Assert.Contains(logs, l => l.ErrorMessage!.StartsWith("Timeout"));
        }
        finally { Ai.Reset(); }
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AI_005_QuotaExceeded()
    {
        try
        {
            Ai.Reset();
            Ai.Next = _ => AiCompletion.Fail(AiCompletionStatus.QuotaExceeded, "HTTP 429 quota");
            var (id, hv) = await LearnerAsync();
            var reply = await AskAsync(hv, "Hint", (await QuestionAsync(4)).QuestionId);
            Assert.Contains("hết hạn mức", Message(reply));
            Assert.Equal(1, Ai.Calls); // no automatic retry
            var log = Assert.Single(await LogsAsync(id));
            Assert.StartsWith("QuotaExceeded", log.ErrorMessage);
        }
        finally { Ai.Reset(); }
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AI_006_RateLimit()
    {
        Ai.Reset();
        var (id, hv) = await LearnerAsync();
        var q = (await QuestionAsync(5)).QuestionId;
        for (var i = 0; i < 20; i++) await AskAsync(hv, "Hint", q); // N = AI:MaxRequestsPerHour = 20
        Assert.Equal(20, Ai.Calls);
        var blocked = await AskAsync(hv, "Hint", q);
        Assert.Equal(20, Ai.Calls);
        Assert.Contains("20 lần", Message(blocked));
        Assert.Equal(AIRequestStatus.RateLimited, (await LogsAsync(id)).Last().Status);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AI_007_InputLengthLimit()
    {
        // The limit applies to the text sent to the provider: AI:MaxInputChars x 6 = 6000 characters.
        Ai.Reset();
        async Task<int> QuestionWithContentAsync(int contentLength) => await Db(async db =>
        {
            var q = new Question
            {
                TopicId = TestData.CD01, Content = new string('n', contentLength), Difficulty = QuestionDifficulty.Easy, QuestionType = QuestionType.SingleChoice,
                IsPublished = true, CreatedById = TestData.Id(TestData.Gv01)
            };
            for (var i = 0; i < 8; i++) q.AnswerOptions.Add(new AnswerOption { Content = new string((char)('a' + i), 500), IsCorrect = i == 0, DisplayOrder = i + 1 });
            db.Questions.Add(q);
            await db.SaveChangesAsync();
            return q.QuestionId;
        });
        var (_, hv) = await LearnerAsync();
        await AskAsync(hv, "Hint", await QuestionWithContentAsync(10));
        Assert.Equal(1, Ai.Calls);
        var extra = 6000 - Ai.LastPrompt!.Length;
        Assert.True(extra is >= 1 and <= 1990, $"prompt length {Ai.LastPrompt.Length}");
        await AskAsync(hv, "Hint", await QuestionWithContentAsync(10 + extra)); // exactly 6000
        Assert.Equal(2, Ai.Calls);
        Assert.Equal(6000, Ai.LastPrompt!.Length);
        var over = await AskAsync(hv, "Hint", await QuestionWithContentAsync(11 + extra)); // 6001
        Assert.Equal(2, Ai.Calls);
        Assert.Contains("quá dài", Message(over));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AI_008_UsageLog()
    {
        try
        {
            Ai.Reset();
            var (id, hv) = await LearnerAsync();
            await Db(async db =>
            {
                for (var i = 0; i < 18; i++) db.AIUsageLogs.Add(new AIUsageLog { UserId = id, Feature = AIFeatures.Hint, Status = AIRequestStatus.Success });
                return await db.SaveChangesAsync();
            });
            var q = (await QuestionAsync(6)).QuestionId;
            await AskAsync(hv, "Hint", q);                                                     // success (19)
            Ai.Next = _ => AiCompletion.Fail(AiCompletionStatus.Unavailable, "HTTP 500");
            await AskAsync(hv, "Hint", q);                                                     // error (20)
            await AskAsync(hv, "Hint", q);                                                     // limited
            var last = (await LogsAsync(id)).TakeLast(3).ToList();
            Assert.Equal([AIRequestStatus.Success, AIRequestStatus.Fallback, AIRequestStatus.RateLimited], last.Select(l => l.Status));
            Assert.All(last, l =>
            {
                Assert.Equal(id, l.UserId);
                Assert.Equal(AIFeatures.Hint, l.Feature);
                Assert.True(l.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
            });
            Assert.True(last[0].InputTokens > 0 && last[0].OutputTokens > 0);
            Assert.DoesNotContain(await Db(db => db.AIUsageLogs.Select(l => l.ErrorMessage + l.Model).ToListAsync()),
                s => s != null && (s.Contains("sk-ant") || s.Contains("ApiKey", StringComparison.OrdinalIgnoreCase)));
        }
        finally { Ai.Reset(); }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_009_NoAiDuringExam()
    {
        Ai.Reset();
        var (_, hv) = await LearnerAsync();
        var attempt = await ExamHelpers.StartAsync(hv, TestData.E01);
        var take = await hv.GetHtmlAsync($"/Examination/Take/{attempt}");
        Assert.DoesNotContain("data-assistant", take);
        var questionId = await Db(db => db.AttemptQuestions.Where(q => q.AttemptId == attempt).Select(q => q.QuestionId).FirstAsync());
        var r = await hv.PostJsonAsync("/Assistant/Hint", new { questionId }, tokenFrom: $"/Examination/Take/{attempt}");
        var body = await r.BodyAsync();
        Assert.Equal(0, Ai.Calls);
        Assert.True(!r.IsSuccessStatusCode || body.Contains("\"error\"", StringComparison.OrdinalIgnoreCase) && !body.Contains("Gợi ý:"),
            $"hint answered during the exam: {Shorten(body)}");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_010_LoginRequired()
    {
        Ai.Reset();
        var anon = Anonymous();
        foreach (var feature in new[] { "Hint", "Explain" })
            AssertBlocked(await anon.PostJsonAsync($"/Assistant/{feature}", new { questionId = 1 }, withToken: false));
        Assert.Equal(0, Ai.Calls);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AI_011_AiDraftsNeedReview()
    {
        try
        {
            var marker = Unique("AIDRAFT");
            Ai.Next = _ => AiCompletion.Ok(JsonSerializer.Serialize(new
            {
                questions = Enumerable.Range(1, 3).Select(i => new
                {
                    content = $"{marker} câu nháp {i}: phím tắt in đậm trong Word?",
                    explanation = "Ctrl+B in đậm.",
                    options = new[] { new { content = "Ctrl+B", isCorrect = true }, new { content = "Ctrl+I", isCorrect = false },
                        new { content = "Ctrl+U", isCorrect = false }, new { content = "Ctrl+E", isCorrect = false } }
                })
            }), 300, 200);
            var gv = await As(TestData.Gv01);
            var gen = await gv.PostFormAsync("/Instructor/AiQuestionDrafts/Generate",
                new { Request__TopicId = TestData.CD01, Request__Count = 3, Request__Difficulty = "Easy", Request__QuestionType = "SingleChoice" },
                tokenFrom: "/Instructor/AiQuestionDrafts");
            var genHtml = await gen.BodyAsync();
            Assert.Contains($"{marker} câu nháp 3", genHtml);
            // save the 3 drafts (form posted back as the page renders it)
            var save = new List<KeyValuePair<string, string?>>
            {
                new("Request.TopicId", TestData.CD01.ToString()), new("Request.Difficulty", "Easy"), new("Request.QuestionType", "SingleChoice"), new("Request.Count", "3")
            };
            for (var i = 0; i < 3; i++)
            {
                save.Add(new($"Drafts[{i}].Selected", "true"));
                save.Add(new($"Drafts[{i}].Content", $"{marker} câu nháp {i + 1}: phím tắt in đậm trong Word?"));
                save.Add(new($"Drafts[{i}].Explanation", "Ctrl+B in đậm."));
                foreach (var (o, j) in new[] { ("Ctrl+B", 0), ("Ctrl+I", 1), ("Ctrl+U", 2), ("Ctrl+E", 3) })
                {
                    save.Add(new($"Drafts[{i}].Options[{j}].Content", o));
                    save.Add(new($"Drafts[{i}].Options[{j}].IsCorrect", j == 0 ? "true" : "false"));
                }
            }
            AssertRedirect(await gv.PostFormAsync("/Instructor/AiQuestionDrafts/Save", save, tokenFrom: "/Instructor/AiQuestionDrafts"));
            var drafts = await Db(db => db.Questions.AsNoTracking().Where(q => q.Content.StartsWith(marker)).ToListAsync());
            Assert.Equal(3, drafts.Count);
            Assert.All(drafts, q => Assert.False(q.IsPublished));
            // 2) not in practice nor in a generated exam
            var hv = (await LearnerAsync()).Client;
            Assert.DoesNotContain(marker, await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD01}&count=50"));
            var attempt = await ExamHelpers.StartAsync(hv, TestData.E01);
            Assert.False(await Db(db => db.AttemptQuestions.AnyAsync(q => q.AttemptId == attempt && q.Content.StartsWith(marker))));
            // 3) gv01 reviews and publishes one
            var one = drafts[0].QuestionId;
            var pub = await gv.PostFormAsync($"/Instructor/Questions/TogglePublish/{one}", tokenFrom: "/Instructor/Questions");
            Assert.True((int)pub.StatusCode is >= 200 and < 400, $"{(int)pub.StatusCode}");
            Assert.Equal(1, await Db(db => db.Questions.CountAsync(q => q.Content.StartsWith(marker) && q.IsPublished)));
        }
        finally { Ai.Reset(); }
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_AI_012_ProviderFromConfiguration()
    {
        // A second host of the same app, started with AI:Provider = Gemini (no code change), on the test database.
        await using var other = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("AI:Provider", "Gemini");
        });
        using var scope = other.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppliedInformaticsTraining.Web.Data.ApplicationDbContext>();
        Assert.Equal(TestAppFactory.DatabaseName, db.Database.GetDbConnection().Database);
        Assert.Equal("Gemini", scope.ServiceProvider.GetRequiredService<IAiTextProvider>().Name);
        await AssertOkAsync(await other.CreateClient(new() { BaseAddress = new Uri("https://localhost") }).GetAsync("/Account/Login"));
    }

    [Fact(Skip = "Not run – Manual: đọc docs/AI_API_REPORT.md (provider, cách tính phí, ước tính, nguồn giá, ngày tra cứu)"), Trait("Priority", "P3")]
    public void TC_AI_013_CostReport() { }
}
