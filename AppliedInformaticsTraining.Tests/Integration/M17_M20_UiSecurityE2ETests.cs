using System.Diagnostics;
using System.Net;
using System.Text.Json;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>
/// M17 - Giao diện. Checked on the HTML the server sends (no browser: Playwright is not installed on this machine),
/// so behaviour that only exists in JavaScript is checked as "the page wires it up".
/// </summary>
[Trait("Module", "M17")]
public class M17_UiTests(AppFixture app) : TestBase(app)
{
    private async Task<(AppClient Client, int AttemptId)> TakingExamAsync()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        var hv = await As(name);
        return (hv, await ExamHelpers.StartAsync(hv, TestData.E01));
    }

    private static bool HasArrowOrTooltip(AngleSharp.Dom.IElement e) =>
        e.QuerySelector("svg, i[class*='arrow'], .bi") is not null || e.TextContent.Contains('←') || e.TextContent.Contains('→')
        || !string.IsNullOrWhiteSpace(e.GetAttribute("title")) || !string.IsNullOrWhiteSpace(e.GetAttribute("aria-label"));

    [Fact, Trait("Priority", "P2")]
    public async Task TC_UI_001_NavigationButtonsHaveIcons()
    {
        var (hv, attempt) = await TakingExamAsync();
        var submitted = await ExamHelpers.StartAndSubmitAsync(App, await As(TestData.Hv02), TestData.E01, 5);
        var gv = await As(TestData.Gv01);
        var pages = new List<(string Url, AppClient Client)>
        {
            ($"/Examination/Take/{attempt}", hv), ($"/Practice?topicId={TestData.CD01}", hv),
            ($"/Instructor/Exams/Attempt/{submitted}", gv), ("/Account/ForgotPassword", Anonymous())
        };
        var missing = new List<string>();
        foreach (var (url, c) in pages)
        {
            var doc = AppClient.Parse(await c.GetHtmlAsync(url));
            foreach (var b in doc.QuerySelectorAll("a, button").Where(e =>
                         System.Text.RegularExpressions.Regex.IsMatch(e.TextContent, "Quay lại|Câu trước|Câu sau|Câu tiếp|Tiếp theo|Trước|Sau") || e.HasAttribute("data-go") && e.ClassList.Contains("btn-nav")))
            {
                if (!HasArrowOrTooltip(b)) missing.Add($"{url}: \"{b.TextContent.Trim()}\"");
            }
        }
        Assert.True(missing.Count == 0, "Without arrow icon or tooltip: " + string.Join("; ", missing));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_UI_002_FirstAndLastQuestionButtons()
    {
        var (hv, attempt) = await TakingExamAsync();
        var doc = AppClient.Parse(await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        var sections = doc.QuerySelectorAll("[data-aq]").ToList();
        Assert.Equal(10, sections.Count);
        var firstPrev = sections[0].QuerySelector("button[data-go='0']");
        Assert.NotNull(firstPrev);
        Assert.True(firstPrev!.HasAttribute("disabled"));
        var last = sections[^1];
        Assert.Null(last.QuerySelector("button[data-go='11']"));
        Assert.Contains("nộp bài", last.QuerySelector("[data-submit]")?.TextContent ?? "");
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_UI_003_ConsistentButtons()
    {
        var (hv, attempt) = await TakingExamAsync();
        var exam = AppClient.Parse(await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        var practice = AppClient.Parse(await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD01}"));
        var examPrev = exam.QuerySelector(".btn-nav")!;
        var practicePrev = practice.QuerySelector(".btn-nav")!;
        Assert.Equal(examPrev.ClassName, practicePrev.ClassName);
        Assert.Equal(examPrev.ParentElement!.ClassName, practicePrev.ParentElement!.ClassName);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_UI_004_LeaveWarning()
    {
        var (hv, attempt) = await TakingExamAsync();
        var doc = AppClient.Parse(await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        var script = doc.QuerySelectorAll("script[src]").Select(s => s.GetAttribute("src")!).FirstOrDefault(s => s.Contains("exam.js"));
        Assert.NotNull(script);
        var js = await (await hv.GetAsync(script!)).Content.ReadAsStringAsync();
        Assert.Contains("beforeunload", js);
        Assert.Contains("preventDefault", js);
        // answers stay: they are kept in the page and saved on the server; a reload shows them again
        var answers = await ExamHelpers.AnswersAsync(App, attempt, 2, 2);
        await ExamHelpers.SaveAsync(hv, attempt, answers);
        var again = AppClient.Parse(await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        foreach (var (aq, o) in answers) Assert.NotNull(again.QuerySelector($"input[name='aq-{aq}'][value='{o[0]}'][checked]"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_UI_005_ExamScreen()
    {
        var (hv, attempt) = await TakingExamAsync();
        var doc = AppClient.Parse(await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        Assert.NotNull(doc.QuerySelector("#exam[data-remaining]"));
        Assert.NotNull(doc.QuerySelector("[data-timer], #timer, .exam-timer, [id*='timer']"));
        Assert.Equal(10, doc.QuerySelectorAll(".palette-btn").Length);
        Assert.Contains("1", doc.QuerySelector(".palette-btn")!.TextContent);
        Assert.NotNull(doc.QuerySelector(".modal"));
        Assert.Contains("nộp", doc.QuerySelector(".modal")!.TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_UI_006_KeyboardAndLabels()
    {
        var (hv, attempt) = await TakingExamAsync();
        var pages = new[] { await Anonymous().GetHtmlAsync("/Account/Login"), await hv.GetHtmlAsync($"/Examination/Take/{attempt}") };
        foreach (var html in pages)
        {
            var doc = AppClient.Parse(html);
            foreach (var input in doc.QuerySelectorAll("input:not([type=hidden]), select, textarea"))
            {
                var id = input.Id;
                var labelled = input.HasAttribute("aria-label") || input.Closest("label") is not null
                               || (id is not null && doc.QuerySelector($"label[for='{id}']") is not null);
                Assert.True(labelled, $"no label: {input.OuterHtml[..Math.Min(120, input.OuterHtml.Length)]}");
            }
            Assert.Empty(doc.QuerySelectorAll("[tabindex]").Where(e => int.TryParse(e.GetAttribute("tabindex"), out var t) && t > 0));
            Assert.All(doc.QuerySelectorAll("button"), b => Assert.False(string.IsNullOrWhiteSpace(b.TextContent) && !b.HasAttribute("aria-label") && !b.HasAttribute("title"),
                b.OuterHtml[..Math.Min(120, b.OuterHtml.Length)]));
        }
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_UI_007_DesktopAndMobile()
    {
        var hv = await As(TestData.Hv01);
        var doc = AppClient.Parse(await hv.GetHtmlAsync("/Examination/History"));
        Assert.Contains("width=device-width", doc.QuerySelector("meta[name=viewport]")?.GetAttribute("content") ?? "");
        var css = string.Concat(await Task.WhenAll(doc.QuerySelectorAll("link[rel=stylesheet]").Select(l => l.GetAttribute("href")!)
            .Where(h => h.StartsWith('/')).Select(async h => await (await hv.GetAsync(h)).Content.ReadAsStringAsync())));
        Assert.Matches("@media[^{]*max-width", css);
        var admin = AppClient.Parse(await (await As(TestData.Admin)).GetHtmlAsync("/Admin/Users"));
        Assert.All(admin.QuerySelectorAll("table"), t => Assert.True(t.Closest(".table-responsive") is not null, "table without horizontal scroll wrapper"));
        Assert.NotNull(doc.QuerySelector("[data-bs-toggle='offcanvas'], .sidebar-toggle, [data-sidebar-toggle], .navbar-toggler"));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_UI_008_ValidationAtField()
    {
        var anon = Anonymous();
        var login = await anon.PostFormAsync("/Account/Login", new { UserName = "", Password = "" });
        Assert.Contains("field-validation-error", await login.BodyAsync());
        var reg = await anon.PostFormAsync("/Account/Register", new { UserName = "ab", Email = "sai", Password = "1", ConfirmPassword = "2", FullName = "" },
            tokenFrom: "/Account/Register");
        var doc = AppClient.Parse(await reg.BodyAsync());
        Assert.True(doc.QuerySelectorAll(".field-validation-error").Length >= 3);
    }

    [Fact(Skip = "Not run – Manual: so màu với bảng màu navy/xanh dương/trắng của kế hoạch"), Trait("Priority", "P3")]
    public void TC_UI_009_ColorPalette() { }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_UI_010_EmptyStates()
    {
        var hv = await As(await NewUserAsync());
        foreach (var url in new[] { "/Examination", "/Examination/History", "/PracticalTask", "/MyClasses", "/Learner" })
        {
            var html = await hv.GetHtmlAsync(url);
            Assert.True(html.Contains("empty-state"), $"{url} has no empty state");
        }
    }
}

/// <summary>M18 - Bảo mật chung và toàn vẹn bài thi.</summary>
[Trait("Module", "M18")]
public class M18_SecurityTests(AppFixture app) : TestBase(app)
{
    private const string Xss = "<script>alert(1)</script>";

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SEC_001_Xss()
    {
        var gv = await As(TestData.Gv01);
        var admin = await As(TestData.Admin);
        // question content and explanation
        var fields = M06_QuestionBankTests.QuestionFields(TestData.CD01, "XSS " + Xss, "SingleChoice", "Easy", M06_QuestionBankTests.Four(0));
        fields.Add(("Explanation", "Giải thích " + Xss));
        fields.Add(("IsPublished", "true"));
        await gv.PostMultipartAsync("/Instructor/Questions/Create", TestFiles.Form([.. fields]), "/Instructor/Questions/Create");
        // module name
        await admin.PostFormAsync("/Admin/Modules/Create", new { Name = "Môn " + Xss, Description = Xss, IsActive = true }, tokenFrom: "/Admin/Modules/Create");
        // reject reason
        var exam = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("SEC001 "), submit: true);
        await ExamForms.PostAsync(admin, "Admin", "Reject", exam, new { reason = "Lý do " + Xss });
        // grading feedback
        var learner = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, learner);
        var hv = await As(learner);
        await Practical.TrySubmitAsync(hv, TestData.PeWord, "x.docx", TestFiles.Docx());
        var sub = (await Practical.SubmissionAsync(App, TestData.PeWord, await UserIdAsync(learner)))!;
        await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{sub.Id}", await Practical.GradeFieldsAsync(App, sub.Id, "Nhận xét " + Xss, "1", "1"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{sub.Id}");
        // removal reason
        var classId = await NewClassAsync(TestData.Gv01);
        var enrollment = await EnrollDirectAsync(classId, await NewUserAsync());
        await gv.PostFormAsync($"/Instructor/Classes/RequestRemoval/{classId}", new { enrollmentId = enrollment, reason = "Lý do " + Xss }, tokenFrom: "/Instructor/Classes");
        Assert.True(await Db(db => db.Questions.AnyAsync(q => q.Content.Contains(Xss))), "the XSS question was not saved, the test cannot check its display");
        var pages = new List<string>
        {
            await gv.GetHtmlAsync("/Instructor/Questions?Search=XSS"), await admin.GetHtmlAsync("/Admin/QuestionBank?search=XSS"),
            await admin.GetHtmlAsync("/Admin/Modules"), await gv.GetHtmlAsync($"/Instructor/Exams/Details/{exam}"),
            await hv.GetHtmlAsync($"/PracticalTask/Details/{TestData.PeWord}"), await admin.GetHtmlAsync("/Admin/RemovalRequests"),
            await (await As(TestData.Hv01)).GetHtmlAsync($"/Practice?topicId={TestData.CD01}&count=50")
        };
        foreach (var html in pages) Assert.DoesNotContain(Xss, html);
        Assert.Contains(pages, p => p.Contains("&lt;script&gt;alert(1)&lt;/script&gt;"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SEC_002_SqlInjection()
    {
        const string inj = "' OR 1=1 --";
        var q = Uri.EscapeDataString(inj);
        var admin = await As(TestData.Admin);
        var gv = await As(TestData.Gv01);
        var hv = await As(TestData.Hv01);
        foreach (var (c, url) in new[] { (admin, $"/Admin/Users?search={q}"), (admin, $"/Admin/QuestionBank?search={q}"), (admin, $"/Admin/Classes?Search={q}"),
                     (admin, $"/Admin/AuditLogs?Search={q}"), (gv, $"/Instructor/Questions?Search={q}"), (gv, $"/Instructor/PracticalExercises?search={q}"),
                     (hv, $"/Progress/Activity?Search={q}"), (admin, $"/Admin/Exams?Search={q}") })
        {
            var r = await c.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        }
        var users = AppClient.Parse(await admin.GetHtmlAsync($"/Admin/Users?search={q}"));
        Assert.DoesNotContain("hv01@test.local", users.Body!.TextContent);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SEC_003_Antiforgery()
    {
        var gv = await As(TestData.Gv01);
        var hv = await As(TestData.Hv01);
        var admin = await As(TestData.Admin);
        var checks = new (AppClient C, string Url, object Body)[]
        {
            (admin, $"/Admin/Exams/Approve/{TestData.E01}", new { note = "x" }),
            (gv, "/Instructor/Exams/Create", new { Title = "Không token", DurationMinutes = 10 }),
            (admin, $"/Admin/Classes/SetLock/{TestData.L01}", new { mode = "Locked", reason = "x" }),
            (hv, $"/Examination/Start/{TestData.E01}", new { })
        };
        foreach (var (c, url, body) in checks)
            Assert.Equal(HttpStatusCode.BadRequest, (await c.PostFormAsync(url, body, withToken: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await hv.PostJsonAsync("/Practice/Check", new { questionId = 1, selectedOptionIds = new[] { 1 } }, withToken: false)).StatusCode);
        Assert.Equal(ClassLockMode.Auto, await Db(db => db.Classes.Where(c => c.ClassId == TestData.L01).Select(c => c.LockMode).FirstAsync()));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SEC_004_HttpsAndCookie()
    {
        // The test host runs with ASPNETCORE_ENVIRONMENT=Testing (not Development) = the production pipeline.
        // The HTTPS port is given as in production (ASPNETCORE_HTTPS_PORT); the in-memory test server has none by itself.
        await using var prod = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("https_port", "443");
        });
        var http = prod.CreateClient(new() { BaseAddress = new Uri("http://localhost"), AllowAutoRedirect = false });
        var r = await http.GetAsync("/Account/Login");
        Assert.True((int)r.StatusCode is 307 or 308 or 301 or 302, $"{(int)r.StatusCode}");
        Assert.StartsWith("https://", r.Headers.Location!.ToString());
        var handler = new CookieCapturingHandler();
        await new AppClient(App.Factory.CreateDefaultClient(new Uri("https://localhost"), handler)).LoginAsync(TestData.Hv01, TestData.Password);
        var cookie = handler.RawSetCookies.First(c => c.StartsWith("AIT.Auth="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SEC_005_NoStackTrace()
    {
        var hv = await As(TestData.Hv01);
        foreach (var url in new[] { "/Examination/Result/abc", "/PracticalTask/Details/xyz", "/Examination/Take/99999999", "/Home/Error" })
        {
            var r = await hv.GetAsync(url);
            var body = await r.Content.ReadAsStringAsync();
            Assert.NotEqual(HttpStatusCode.InternalServerError, r.StatusCode);
            foreach (var leak in new[] { "   at ", "StackTrace", "Exception:", "SELECT ", "Microsoft.EntityFrameworkCore", "SqlException" })
                Assert.DoesNotContain(leak, body);
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SEC_006_PasswordsHashed()
    {
        var rows = await Db(db => db.Users.AsNoTracking().Select(u => new { u.UserName, u.PasswordHash }).ToListAsync());
        Assert.All(rows.Where(r => r.PasswordHash != null), r =>
        {
            Assert.NotEqual(TestData.Password, r.PasswordHash);
            Assert.StartsWith("AQAAAA", r.PasswordHash);
        });
        var columns = await Db(db => db.Database.SqlQueryRaw<string>(
            "SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'AspNetUsers'").ToListAsync());
        Assert.DoesNotContain(columns, c => c.Equals("Password", StringComparison.OrdinalIgnoreCase));
    }

    [Fact, Trait("Priority", "P1")]
    public void TC_SEC_007_NoSecretsCommitted()
    {
        var root = Path.GetFullPath(Path.Combine(AppFixture.WebProjectDir(), ".."));
        var p = Process.Start(new ProcessStartInfo("git", "ls-files") { WorkingDirectory = root, RedirectStandardOutput = true, UseShellExecute = false })!;
        var tracked = p.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        p.WaitForExit();
        Assert.NotEmpty(tracked);
        var secret = new System.Text.RegularExpressions.Regex(
            @"(Password|Pwd)=[^;""\s{}]{3,}|sk-ant-[A-Za-z0-9_\-]{20,}|AIza[0-9A-Za-z_\-]{30,}|""(ApiKey|Password)""\s*:\s*""[^""]+""",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var hits = new List<string>();
        foreach (var f in tracked.Select(t => Path.Combine(root, t.Trim())).Where(File.Exists)
                     .Where(f => new[] { ".json", ".cs", ".config", ".yml", ".yaml", ".env" }.Contains(Path.GetExtension(f)))
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}AppliedInformaticsTraining.Tests{Path.DirectorySeparatorChar}")))
        {
            foreach (var line in File.ReadLines(f))
                if (secret.IsMatch(line) && !line.TrimStart().StartsWith("//") && !line.Contains("Password = \"\"") && !line.Contains("options.Password"))
                    hits.Add($"{Path.GetRelativePath(root, f)}: {line.Trim()[..Math.Min(100, line.Trim().Length)]}");
        }
        Assert.True(hits.Count == 0, string.Join("\n", hits));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SEC_008_ExamIntegrityLog()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        var hv = await As(name);
        var attempt = await ExamHelpers.StartAsync(hv, TestData.E01);
        for (var i = 0; i < 2; i++)
            await hv.PostJsonAsync("/Examination/TabHidden", new { attemptId = attempt, answers = new Dictionary<int, int[]>() }, tokenFrom: "/Examination/History");
        // reconnect: exam.js reports it ('online' event), then saves again
        await hv.PostJsonAsync("/Examination/Reconnected", new { attemptId = attempt, offlineSeconds = 30 }, tokenFrom: "/Examination/History");
        await ExamHelpers.SaveAsync(hv, attempt, await ExamHelpers.AnswersAsync(App, attempt, 3, 3));
        await ExamHelpers.SubmitAsync(hv, attempt, await ExamHelpers.AnswersAsync(App, attempt, 3, 3));
        var logs = await Db(db => db.AuditLogs.AsNoTracking().Where(l => l.Target == $"Attempt #{attempt}").OrderBy(l => l.Id).ToListAsync());
        Assert.Equal(2, (await ExamHelpers.AttemptAsync(App, attempt)).TabSwitchCount);
        Assert.Contains(logs, l => l.Action.Contains("start", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(logs, l => l.Action.Contains("submit", StringComparison.OrdinalIgnoreCase));
        Assert.True(logs.Count(l => l.Action.Contains("tab", StringComparison.OrdinalIgnoreCase)) >= 2,
            $"tab switches are only counted, not logged with their time. Events: {string.Join(", ", logs.Select(l => l.Action))}");
        Assert.Contains(logs, l => l.Action.Contains("connect", StringComparison.OrdinalIgnoreCase));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SEC_009_RegradeHistory()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        await Practical.TrySubmitAsync(await As(name), TestData.PeWord, "x.docx", TestFiles.Docx());
        var sub = (await Practical.SubmissionAsync(App, TestData.PeWord, await UserIdAsync(name)))!;
        var gv = await As(TestData.Gv01);
        await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{sub.Id}", await Practical.GradeFieldsAsync(App, sub.Id, "Lần 1", "1", "5"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{sub.Id}");
        await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{sub.Id}", await Practical.GradeFieldsAsync(App, sub.Id, "Lần 2", "2", "7"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{sub.Id}");
        var log = await Db(db => db.AuditLogs.AsNoTracking().Where(l => l.Target == $"Submission #{sub.Id}").OrderBy(l => l.Id).ToListAsync());
        var regrade = log.LastOrDefault(l => l.Action.Contains("re-graded"));
        Assert.NotNull(regrade);
        Assert.Equal(TestData.Id(TestData.Gv01), regrade!.UserId);
        Assert.Contains("9", regrade.Details);
        Assert.True(regrade.Details!.Contains('6'), $"the old score (6) is not recorded: \"{regrade.Details}\"");
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SEC_010_LogsReadOnly()
    {
        var admin = await As(TestData.Admin);
        var page = AppClient.Parse(await admin.GetHtmlAsync("/Admin/AuditLogs"));
        Assert.Empty(page.QuerySelectorAll("form[method=post]").Where(f => (f.GetAttribute("action") ?? "").Contains("AuditLogs", StringComparison.OrdinalIgnoreCase)));
        var id = await Db(db => db.AuditLogs.OrderBy(l => l.Id).Select(l => l.Id).FirstAsync());
        var count = await Db(db => db.AuditLogs.CountAsync());
        foreach (var url in new[] { $"/Admin/AuditLogs/Delete/{id}", $"/Admin/AuditLogs/Edit/{id}", "/Admin/AuditLogs/Clear", $"/Admin/AiUsage/Delete/{id}" })
        {
            var r = await admin.PostFormAsync(url, new { id }, tokenFrom: "/Admin/AuditLogs");
            Assert.True((int)r.StatusCode is 404 or 405 or 400, $"{url}: {(int)r.StatusCode}");
        }
        Assert.True(await Db(db => db.AuditLogs.AnyAsync(l => l.Id == id)));
        Assert.True(await Db(db => db.AuditLogs.CountAsync()) >= count);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_SEC_011_LargeListsFast()
    {
        var have = await Db(db => db.Questions.CountAsync());
        if (have < 300)
            await Db(async db =>
            {
                for (var i = have; i < 300; i++)
                {
                    var q = new Question
                    {
                        TopicId = TestData.CD03, Content = $"Câu số lượng lớn {i}", Difficulty = QuestionDifficulty.Medium, QuestionType = QuestionType.SingleChoice,
                        IsPublished = true, CreatedById = TestData.Id(TestData.Gv01)
                    };
                    q.AnswerOptions.Add(new AnswerOption { Content = "A", IsCorrect = true, DisplayOrder = 1 });
                    q.AnswerOptions.Add(new AnswerOption { Content = "B", DisplayOrder = 2 });
                    db.Questions.Add(q);
                }
                return await db.SaveChangesAsync();
            });
        Assert.True(await Db(db => db.PracticalExercises.CountAsync()) >= 150);
        var admin = await As(TestData.Admin);
        foreach (var url in new[] { "/Admin/PracticalExercises", "/Admin/QuestionBank" })
        {
            await admin.GetAsync(url); // warm-up (view compilation)
            var sw = Stopwatch.StartNew();
            var html = await admin.GetHtmlAsync(url);
            sw.Stop();
            Assert.Contains("pagination", html);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), $"{url}: {sw.ElapsedMilliseconds} ms");
        }
    }
}

/// <summary>M19 - Tính năng nâng cao (tùy chọn). Not implemented -> Blocked – chưa triển khai (not a failure).</summary>
[Trait("Module", "M19")]
public class M19_OptionalTests(AppFixture app) : TestBase(app)
{
    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_001_AdaptivePractice()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        var hv = await As(name);
        async Task AnswerAsync(int topicId, bool right, int n)
        {
            var key = await Db(async db => (await db.Questions.Where(q => q.TopicId == topicId && q.IsPublished && q.QuestionType == QuestionType.SingleChoice)
                .Include(q => q.AnswerOptions).OrderBy(q => q.QuestionId).Take(n).ToListAsync()));
            foreach (var q in key)
                await M07_PracticeTests.CheckAsync(hv, q.QuestionId,
                    [q.AnswerOptions.First(o => o.IsCorrect == right).OptionId], topicId);
        }
        await AnswerAsync(TestData.CD01, true, 6);
        await AnswerAsync(TestData.CD02, true, 6);
        await AnswerAsync(TestData.CD03, false, 6);
        var r = await hv.GetAsync("/Progress/AdaptiveSet?count=10");
        await AssertOkAsync(r);
        var ids = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("questionIds").EnumerateArray().Select(e => e.GetInt32()).ToList();
        var topics = await Db(db => db.Questions.Where(q => ids.Contains(q.QuestionId)).Select(q => new { q.QuestionId, q.TopicId }).ToListAsync());
        // "Ưu tiên": the weakest topic comes first and has the most questions of the set
        var byTopic = topics.GroupBy(t => t.TopicId).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(TestData.CD03, topics.First(t => t.QuestionId == ids[0]).TopicId);
        Assert.True(byTopic.GetValueOrDefault(TestData.CD03) >= byTopic.Values.Max(), $"per topic: {string.Join(", ", byTopic)}");
        var wrong = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD03 && q.IsPublished && q.QuestionType == QuestionType.SingleChoice)
            .OrderBy(q => q.QuestionId).Take(6).Select(q => q.QuestionId).ToListAsync());
        Assert.True(ids.Intersect(wrong).Any(), "questions answered wrong are not scheduled again");
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_002_PointsBadgesLeaderboard()
    {
        var (hv, friend, stranger) = (await NewUserAsync(), await NewUserAsync(), await NewUserAsync());
        await NewClassAsync(TestData.Gv01, false, hv, friend);
        var id = await UserIdAsync(hv);
        await Db(async db =>
        {
            var questions = await db.Questions.Where(q => q.IsPublished).Take(12).ToListAsync();
            foreach (var q in questions) // 12 different questions; the first one is answered twice and counts once
                for (var n = 0; n < (q == questions[0] ? 2 : 1); n++)
                    db.LearningActivities.Add(new LearningActivity { LearnerId = id, TopicId = q.TopicId, QuestionId = q.QuestionId, Source = LearningActivitySource.Practice, IsCorrect = true });
            return await db.SaveChangesAsync();
        });
        var doc = await (await As(hv)).GetDocAsync("/Achievements");
        Assert.Equal("24", doc.QuerySelector(".kpi-value")!.TextContent);
        Assert.Contains(doc.QuerySelectorAll(".badge-card.is-earned"), b => b.TextContent.Contains("Khởi động"));
        Assert.DoesNotContain(doc.QuerySelectorAll(".badge-card.is-earned"), b => b.TextContent.Contains("Trăm câu đúng"));
        var board = doc.QuerySelectorAll("table")[0].TextContent;
        Assert.Contains(hv, board);
        Assert.Contains(friend, board);
        Assert.DoesNotContain(stranger, board);
        Assert.DoesNotContain("@test.local", doc.DocumentElement.OuterHtml);
    }

    /// <summary>Supplementary check for TC-OPT-002: the quick-quiz leaderboard that exists shows no e-mail.</summary>
    [Fact, Trait("Priority", "P3"), Trait("Kind", "Supplementary")]
    public async Task TC_OPT_002_Supplementary_LeaderboardNoEmail()
    {
        var html = await (await As(TestData.Hv01)).GetHtmlAsync($"/QuickQuiz/Leaderboard?topicId={TestData.CD01}");
        Assert.DoesNotContain("@test.local", html);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_003_Export()
    {
        await ExamHelpers.StartAndSubmitAsync(App, await As(TestData.Hv01), TestData.E01, 6);
        var gv = await As(TestData.Gv01);
        var r = await gv.GetAsync($"/Instructor/Analytics/Export?ClassId={TestData.L01}&report=topics");
        await AssertOkAsync(r);
        var csv = await r.Content.ReadAsStringAsync();
        Assert.Contains("Word", csv);
        AssertBlocked(await (await As(TestData.Hv01)).GetAsync($"/Instructor/Analytics/Export?ClassId={TestData.L01}"));
    }

    private static byte[] Workbook(byte[] template, params string[][] rows)
    {
        using var book = new ClosedXML.Excel.XLWorkbook(new MemoryStream(template));
        var ws = book.Worksheet(1);
        ws.Rows(2, 20).Clear(ClosedXML.Excel.XLClearOptions.Contents);
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++) ws.Cell(r + 2, c + 1).SetValue(rows[r][c]);
        using var ms = new MemoryStream();
        book.SaveAs(ms);
        return ms.ToArray();
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_004_ImportQuestions()
    {
        var gv = await As(TestData.Gv01);
        var template = await (await gv.GetAsync("/Instructor/QuestionImport/Template")).Content.ReadAsByteArrayAsync();
        var (module, topic) = await Db(async db => { var t = await db.Topics.Include(x => x.Module).FirstAsync(x => x.TopicId == TestData.CD01); return (t.Module!.Name, t.Name); });
        string one = Unique("OPT004 một "), many = Unique("OPT004 nhiều ");
        string[] good1 = [module, topic, one, "Một đáp án", "Dễ", "=1+1", "Hai", "Ba", "", "", "", "A", "Vì sao", "Có"];
        string[] good2 = [module, topic, many, "Nhiều đáp án", "Khó", "Một", "Hai", "Ba", "", "", "", "A, C", "", "Không"];
        string[] bad = [module, topic, Unique("OPT004 sai "), "Một đáp án", "Dễ", "Một", "Hai", "", "", "", "", "D", "", "Có"];
        Task<HttpResponseMessage> Send(byte[] file, string name = "cau-hoi.xlsx") =>
            gv.PostMultipartAsync("/Instructor/QuestionImport", TestFiles.Form(("file", (name, file))), "/Instructor/QuestionImport");

        // One bad row: nothing is saved, and the page names the row.
        var page = Text(await (await Send(Workbook(template, good1, bad))).BodyAsync());
        Assert.Contains("Chưa lưu câu nào", page);
        Assert.Contains("\"D\" không có nội dung", page);
        Assert.Equal(0, await Db(db => db.Questions.CountAsync(q => q.Content == one)));

        Assert.Contains("Đã thêm 2 câu hỏi", Text(await (await Send(Workbook(template, good1, good2))).BodyAsync()));
        var saved = await Db(db => db.Questions.Include(q => q.AnswerOptions).Where(q => q.Content == one || q.Content == many).ToListAsync());
        var q1 = saved.Single(q => q.Content == one);
        Assert.Equal((true, QuestionType.SingleChoice, TestData.Id(TestData.Gv01)), (q1.IsPublished, q1.QuestionType, q1.CreatedById));
        Assert.Equal("=1+1", q1.AnswerOptions.Single(o => o.IsCorrect).Content);
        Assert.Equal(["Một", "Ba"], saved.Single(q => q.Content == many).AnswerOptions.Where(o => o.IsCorrect).OrderBy(o => o.DisplayOrder).Select(o => o.Content));

        // Importing the same file again adds nothing; files that are not a workbook are refused.
        Assert.Contains("Bỏ qua 2 câu", Text(await (await Send(Workbook(template, good1, good2))).BodyAsync()));
        Assert.Contains("Không đọc được file", Text(await (await Send(TestFiles.Exe())).BodyAsync()));
        Assert.Contains("Chỉ nhận file .xlsx", Text(await (await Send(template, "a.docx")).BodyAsync()));
        AssertBlocked(await (await As(TestData.Hv01)).GetAsync("/Instructor/QuestionImport"));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_007_ExportQuestionBank()
    {
        async Task<List<string>> Contents(string user, string url)
        {
            var r = await (await As(user)).GetAsync(url);
            await AssertOkAsync(r);
            using var book = new ClosedXML.Excel.XLWorkbook(await r.Content.ReadAsStreamAsync());
            return book.Worksheet(1).RowsUsed().Skip(1).Select(x => x.Cell(3).GetString()).ToList();
        }
        var other = await Db(db => db.Questions.Where(q => q.QuestionId == TestData.QuestionOfGv03).Select(q => q.Content).FirstAsync());
        var mine = await Contents(TestData.Gv01, $"/Instructor/QuestionImport/Export?TopicId={TestData.CD01}");
        var gv01 = TestData.Id(TestData.Gv01);
        Assert.Equal(await Db(db => db.Questions.CountAsync(q => q.TopicId == TestData.CD01 && q.CreatedById == gv01)), mine.Count);
        Assert.DoesNotContain(other, mine);
        Assert.Contains(other, await Contents(TestData.Admin, "/Admin/QuestionImport/Export"));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_008_ExportExamResultsAndClassReport()
    {
        var hv = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, hv);
        await ExamHelpers.StartAndSubmitAsync(App, await As(hv), TestData.E01, 6);
        var gv = await As(TestData.Gv01);
        using (var book = new ClosedXML.Excel.XLWorkbook(await (await gv.GetAsync($"/Instructor/Exams/ExportAttempts/{TestData.E01}?Search={hv}")).Content.ReadAsStreamAsync()))
        {
            var row = Assert.Single(book.Worksheet(1).RowsUsed().Skip(1));
            Assert.Equal(hv, row.Cell(3).GetString());
            Assert.Equal(6, row.Cell(8).GetDouble());
        }
        AssertBlocked(await (await As(TestData.Gv03)).GetAsync($"/Instructor/Exams/ExportAttempts/{TestData.E01}"));
        using (var book = new ClosedXML.Excel.XLWorkbook(await (await gv.GetAsync($"/Instructor/Analytics/ExportExcel?ClassId={TestData.L01}")).Content.ReadAsStreamAsync()))
        {
            Assert.Equal(["Tổng quan", "Học viên", "Tỉ lệ đạt", "Chủ đề", "Học viên x chủ đề", "Câu hỏi"], book.Worksheets.Select(w => w.Name));
            Assert.Contains(book.Worksheet("Học viên").Column(2).CellsUsed(), c => c.GetString() == hv);
        }
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_005_AutoCheckOfficeFile()
    {
        var id = await Db(async db =>
        {
            var e = new PracticalExercise
            {
                Title = Unique("OPT005 Excel tự kiểm "), Description = "Tính tổng", TopicId = TestData.CD03, OfficeApp = OfficeApp.Excel, MaxScore = 10,
                CreatedById = TestData.Id(TestData.Gv01),
                Checklists =
                {
                    new GradingChecklist { Criterion = "C1 = tổng A1:B1", Points = 5, CheckCell = "C1", ExpectedValue = "3", OrderIndex = 1 },
                    new GradingChecklist { Criterion = "D1 = 10", Points = 5, CheckCell = "D1", ExpectedValue = "10", OrderIndex = 2 }
                }
            };
            db.PracticalExercises.Add(e);
            await db.SaveChangesAsync();
            return e.Id;
        });
        await Practical.AssignAsync(App, TestData.L01, id, TestData.Gv01, dueAt: DateTime.Now.AddDays(2));
        var hv = await As(TestData.Hv01);
        var sheet = JsonSerializer.Serialize(new { cells = new[] { new[] { "1", "2", "=SUM(A1:B1)", "9" } } });
        var r = await hv.PostJsonAsync("/PracticalTask/CheckSheet", new { exerciseId = id, sheet }, tokenFrom: $"/PracticalTask/Details/{id}");
        var json = JsonDocument.Parse(await r.BodyAsync()).RootElement;
        Assert.True(json.GetProperty("ok").GetBoolean(), json.GetRawText());
        var results = json.GetProperty("results").EnumerateArray().Select(x => x.GetProperty("passed").GetBoolean()).ToList();
        Assert.Equal([true, false], results);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_006_Certificate()
    {
        var hv = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, hv);
        var c = await As(hv);
        var failed = await ExamHelpers.StartAndSubmitAsync(App, c, TestData.E01, 0);
        var passed = await ExamHelpers.StartAndSubmitAsync(App, c, TestData.E01, 10);
        foreach (var url in new[] { $"/Examination/ResultSlip/{failed}", $"/Examination/ResultSlip/{passed}", $"/Examination/Certificate/{passed}" })
        {
            var r = await c.GetAsync(url);
            await AssertOkAsync(r);
            Assert.Equal("application/pdf", r.Content.Headers.ContentType!.MediaType);
            Assert.Equal("%PDF"u8.ToArray(), (await r.Content.ReadAsByteArrayAsync())[..4]);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/Examination/Certificate/{failed}")).StatusCode);
        Assert.DoesNotContain("Chứng nhận PDF", Text(await c.GetHtmlAsync($"/Examination/Result/{failed}")));
        var other = await As(TestData.Hv02); // somebody else's attempt
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Examination/Certificate/{passed}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Examination/ResultSlip/{passed}")).StatusCode);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_009_StudyPlanFromExamDate()
    {
        using var _ = Clock.Use();
        Clock.SetLocalNow(DateTime.Today.AddHours(10)); // away from midnight
        var hv = await NewUserAsync();
        var c = await As(hv);
        var today = DateOnly.FromDateTime(DateTime.Today);
        Task<HttpResponseMessage> Create(DateOnly date) => c.PostFormAsync("/StudyPlan/Create",
            new Dictionary<string, string> { ["Form.Goal"] = "Thi thử MOS", ["Form.TargetDate"] = date.ToString("yyyy-MM-dd"), ["Form.ModuleId"] = TestData.MH01.ToString() }, tokenFrom: "/StudyPlan");
        await AssertFormRejectedAsync(await Create(today));
        await AssertFormRejectedAsync(await Create(today.AddDays(121)));
        AssertRedirect(await Create(today.AddDays(8)));

        var id = await UserIdAsync(hv);
        var items = await Db(db => db.StudyPlanItems.Include(i => i.Topic).Where(i => i.StudyPlan!.LearnerId == id).OrderBy(i => i.Day).ToListAsync());
        Assert.Equal(Enumerable.Range(0, 8).Select(today.AddDays), items.Select(i => i.Day).Distinct());
        Assert.Equal([today.AddDays(6), today.AddDays(7)], items.Where(i => i.Kind == StudyPlanItemKind.MockExam).Select(i => i.Day));
        Assert.All(items.Where(i => i.Kind == StudyPlanItemKind.Topic), i => Assert.Equal(TestData.MH01, i.Topic!.ModuleId));

        // Ticking is private to the owner.
        var first = items[0].StudyPlanItemId;
        Assert.Equal(HttpStatusCode.NotFound, (await (await As(TestData.Hv02)).PostFormAsync($"/StudyPlan/Toggle/{first}", tokenFrom: "/StudyPlan")).StatusCode);
        AssertRedirect(await c.PostFormAsync($"/StudyPlan/Toggle/{first}", tokenFrom: "/StudyPlan"));
        Assert.NotNull(await Db(db => db.StudyPlanItems.Where(i => i.StudyPlanItemId == first).Select(i => i.DoneAt).FirstAsync()));

        // Answering the questions of the day finishes the topic without a tick.
        var topicItem = items.First(i => i.Kind == StudyPlanItemKind.Topic && i.StudyPlanItemId != first);
        await Db(async db =>
        {
            var q = await db.Questions.FirstAsync(x => x.TopicId == topicItem.TopicId);
            for (var n = 0; n < topicItem.QuestionTarget; n++)
                db.LearningActivities.Add(new LearningActivity { LearnerId = id, TopicId = q.TopicId, QuestionId = q.QuestionId, Source = LearningActivitySource.Practice, IsCorrect = false,
                    OccurredAt = topicItem.Day.ToDateTime(new TimeOnly(9, 0)).ToUniversalTime() });
            return await db.SaveChangesAsync();
        });
        Assert.Equal(2, (await c.GetDocAsync("/StudyPlan")).QuerySelectorAll(".plan-item.is-done").Length);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_OPT_010_Reminders()
    {
        var hv = await NewUserAsync();
        var c = await As(hv);
        Assert.Empty((await c.GetDocAsync("/Learner")).QuerySelectorAll(".reminder-item"));

        var classId = await NewClassAsync(TestData.Gv01, false, hv);
        await Practical.AssignAsync(App, classId, TestData.PeWord, TestData.Gv01, dueAt: DateTime.Now.AddHours(20));
        var id = await UserIdAsync(hv);
        await Db(async db =>
        {
            db.ReviewItems.Add(new ReviewItem { LearnerId = id, QuestionId = TestData.MultiQuestion, DueAt = DateTime.UtcNow.AddHours(-1), WrongCount = 1 });
            db.StudyPlans.Add(new StudyPlan { LearnerId = id, Goal = "Thi Word", TargetDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                Items = { new StudyPlanItem { Day = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)), Kind = StudyPlanItemKind.MockExam } } });
            return await db.SaveChangesAsync();
        });
        var items = (await c.GetDocAsync("/Learner")).QuerySelectorAll(".reminder-menu .reminder-item").Select(a => a.TextContent).ToList();
        foreach (var expected in new[] { "còn 1 bài chưa nộp", "Còn 3 ngày đến kỳ thi: Thi Word", "1 mục trong kế hoạch đã quá ngày", "1 câu làm sai" })
            Assert.Contains(items, t => t.Contains(expected));
    }
}

/// <summary>M20 - Kịch bản đầu cuối, chạy qua HTTP thật của ứng dụng (cookie, antiforgery, redirect), không qua trình duyệt.</summary>
[Trait("Module", "M20")]
public class M20_EndToEndTests(AppFixture app) : TestBase(app)
{
    [Fact, Trait("Priority", "P1")]
    public async Task TC_E2E_001_FullFlow()
    {
        var admin = await As(TestData.Admin);
        // 1) Admin: module, topic, class, learner
        var module = Unique("E2E Môn ");
        AssertRedirect(await admin.PostFormAsync("/Admin/Modules/Create", new { Name = module, Description = "Môn E2E", IsActive = true }, tokenFrom: "/Admin/Modules/Create"));
        var moduleId = await Db(db => db.Modules.Where(m => m.Name == module).Select(m => m.ModuleId).FirstAsync());
        var topic = Unique("E2E Chủ đề ");
        AssertRedirect(await admin.PostFormAsync("/Admin/Topics/Create", new { ModuleId = moduleId, Name = topic, Description = "x", DisplayOrder = 1, IsActive = true },
            tokenFrom: "/Admin/Topics/Create"));
        var topicId = await Db(db => db.Topics.Where(t => t.Name == topic).Select(t => t.TopicId).FirstAsync());
        var code = Unique("E2E");
        AssertRedirect(await admin.PostFormAsync("/Admin/Classes/Create", new List<KeyValuePair<string, string?>>
        {
            new("Code", code), new("Name", "Lớp E2E"), new("ModuleId", moduleId.ToString()), new("InstructorId", TestData.Id(TestData.Gv02)),
            new("StartDate", DateTime.Today.AddDays(-3).ToString("yyyy-MM-dd")), new("EndDate", DateTime.Today.AddDays(30).ToString("yyyy-MM-dd")),
            new("SessionCount", "8"), new("StudyDays", "Monday"), new("StudyDays", "Thursday")
        }, tokenFrom: "/Admin/Classes/Create"));
        var classId = await Db(db => db.Classes.Where(c => c.Code == code).Select(c => c.ClassId).FirstAsync());
        var learner = await NewUserAsync(prefix: "e2e");
        AssertRedirect(await admin.PostFormAsync($"/Admin/Classes/Enroll/{classId}", new { userNames = learner }, tokenFrom: $"/Admin/Classes/Details/{classId}"));
        var learnerId = await UserIdAsync(learner);
        Assert.True(await Db(db => db.ClassEnrollments.AnyAsync(e => e.ClassId == classId && e.LearnerId == learnerId)));

        // 2) Instructor: 6 published questions and one practical exercise
        var gv = await As(TestData.Gv02);
        for (var i = 1; i <= 6; i++)
        {
            var f = M06_QuestionBankTests.QuestionFields(topicId, $"E2E câu {i} {code}?", "SingleChoice", "Easy", M06_QuestionBankTests.Four(0));
            f.Add(("IsPublished", "true"));
            f.Add(("Explanation", $"Giải thích E2E {i}"));
            AssertRedirect(await gv.PostMultipartAsync("/Instructor/Questions/Create", TestFiles.Form([.. f]), "/Instructor/Questions/Create"));
        }
        Assert.Equal(6, await Db(db => db.Questions.CountAsync(q => q.TopicId == topicId && q.IsPublished)));
        var exTitle = Unique("E2E Bài Word ");
        var exerciseId = await Practical.CreateAsync(App, gv, exTitle, OfficeApp.Word, topicId, starter: TestFiles.Docx(), sample: TestFiles.Docx());
        var setTitle = Unique("E2E Bộ đề ");
        AssertRedirect(await gv.PostFormAsync("/Instructor/PracticeSets/Create",
            new List<KeyValuePair<string, string?>> { new("Title", setTitle), new("ExerciseIds", exerciseId.ToString()) }, tokenFrom: "/Instructor/PracticeSets/Create"));
        var setId = await Db(db => db.PracticeSets.Where(s => s.Title == setTitle).Select(s => s.Id).FirstAsync());
        AssertRedirect(await gv.PostMultipartAsync($"/Instructor/PracticeSets/Assign/{setId}", TestFiles.Form(("Assign.ClassId", classId),
            ("Assign.OpenAt", DateTime.Now.AddHours(-1).ToString("yyyy-MM-ddTHH:mm")), ("Assign.DueAt", DateTime.Now.AddDays(3).ToString("yyyy-MM-ddTHH:mm")),
            ("Assign.SolutionMode", "AfterGraded")), $"/Instructor/PracticeSets/Details/{setId}"));

        // 3) exam: instructor submits, admin approves, instructor publishes to the class
        var examTitle = Unique("E2E Đề ");
        var examId = await ExamForms.CreateAsync(App, gv, "Instructor", examTitle, [new ExamForms.Rule(topicId, 4)], submit: true, duration: 20);
        AssertRedirect(await ExamForms.PostAsync(admin, "Admin", "Approve", examId, new { note = "Đạt" }));
        var publish = await gv.PostFormAsync($"/Instructor/Exams/Publish/{examId}", new { classIds = classId }, tokenFrom: $"/Instructor/Exams/Details/{examId}");
        Assert.True(await Db(db => db.Exams.AnyAsync(e => e.ExamId == examId && e.IsPublished && e.Classes.Any(c => c.ClassId == classId))),
            $"step 3: the instructor could not publish the approved exam to the class ({(int)publish.StatusCode})");

        // 4) practice
        var hv = await As(learner);
        var practice = AppClient.Parse(await hv.GetHtmlAsync($"/Practice?topicId={topicId}&count=6"));
        var qIds = practice.QuerySelectorAll("section.practice-question[data-question-id]").Select(e => int.Parse(e.GetAttribute("data-question-id")!)).ToList();
        Assert.Equal(6, qIds.Count);
        foreach (var qid in qIds)
        {
            var correct = await Db(db => db.AnswerOptions.Where(o => o.QuestionId == qid && o.IsCorrect).Select(o => o.OptionId).ToArrayAsync());
            Assert.True((await M07_PracticeTests.CheckAsync(hv, qid, correct, topicId)).GetProperty("isCorrect").GetBoolean());
        }
        // 5) exam and result
        var attempt = await ExamHelpers.StartAndSubmitAsync(App, hv, examId, 3);
        var a = await ExamHelpers.AttemptAsync(App, attempt);
        Assert.Equal(75m, a.Score);
        Assert.Contains("75", Text(await hv.GetHtmlAsync($"/Examination/Result/{attempt}")));
        // 6) practical submission
        Assert.True((await Practical.TrySubmitAsync(hv, exerciseId, "bai-e2e.docx", TestFiles.Docx())).Ok);
        var sub = (await Practical.SubmissionAsync(App, exerciseId, learnerId))!;
        // 7) grading
        AssertRedirect(await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{sub.Id}", await Practical.GradeFieldsAsync(App, sub.Id, "E2E tốt", "2", "6"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{sub.Id}"));
        // 8) learner sees score, feedback and progress
        var details = Text(await hv.GetHtmlAsync($"/PracticalTask/Details/{exerciseId}"));
        Assert.Contains("E2E tốt", details);
        Assert.Matches("8(\\.0+)?\\s*/\\s*10", details);
        var progress = await Db(db => db.LearnerTopicProgress.AsNoTracking().FirstAsync(p => p.LearnerId == learnerId && p.TopicId == topicId));
        Assert.Equal(10, progress.AnsweredCount); // 6 practice + 4 exam
        Assert.Equal(9, progress.CorrectCount);
        Assert.Contains(topic, Text(await hv.GetHtmlAsync("/Progress")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_E2E_002_EndOfCourse()
    {
        using var clock = Clock.Use();
        var learner = await NewUserAsync();
        var classId = await NewClassAsync(TestData.Gv01, false, learner);
        var end = DateTime.Today.AddDays(1);
        await Db(async db =>
        {
            var c = await db.Classes.FirstAsync(x => x.ClassId == classId);
            c.EndDate = end;
            return await db.SaveChangesAsync();
        });
        var sample = TestFiles.DocxOfSize(2468);
        var exercise = await Practical.CreateAsync(App, await As(TestData.Gv01), Unique("E2E002 "), sample: sample);
        var other = await Practical.CreateAsync(App, await As(TestData.Gv01), Unique("E2E002 khác "));
        await Practical.AssignAsync(App, classId, exercise, TestData.Gv01, dueAt: end.AddHours(12), mode: SolutionOpenMode.AfterDue);
        await Practical.AssignAsync(App, classId, other, TestData.Gv01, dueAt: end.AddDays(10));
        Assert.True((await Practical.TrySubmitAsync(await As(learner), exercise, "bai.docx", TestFiles.Docx())).Ok);
        // 1) time passes the class end date
        Clock.SetLocalNow(end.AddDays(2).AddHours(9));
        var hv = await As(learner);
        // 2) results still visible
        await AssertOkAsync(await hv.GetAsync($"/PracticalTask/Details/{exercise}"));
        await AssertOkAsync(await hv.GetAsync("/Examination/History"));
        // 3) a new submission is blocked
        Assert.False((await Practical.TrySubmitAsync(hv, other, "moi.docx", TestFiles.Docx())).Ok);
        Assert.Null(await Practical.SubmissionAsync(App, other, await UserIdAsync(learner)));
        // 4) the solution opened after the deadline can be downloaded
        var r = await hv.GetAsync($"/PracticalTask/Sample/{exercise}");
        await AssertOkAsync(r);
        Assert.Equal(sample, await r.Content.ReadAsByteArrayAsync());
    }
}
