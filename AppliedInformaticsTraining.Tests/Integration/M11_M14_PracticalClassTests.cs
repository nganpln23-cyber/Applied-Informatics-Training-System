using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>Practical exercise helpers (PracticalExercisesController, PracticalTaskController, PracticeSets).</summary>
public static class Practical
{
    public static List<(string Name, object Value)> ExerciseFields(string title, OfficeApp kind, int topicId, decimal maxScore,
        params (string Criterion, string Points)[] checklist)
    {
        var f = new List<(string, object)>
        {
            ("Title", title), ("Description", "Hướng dẫn " + title), ("TopicId", topicId), ("OfficeApp", kind.ToString()),
            ("MaxScore", maxScore.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("SolutionNote", "Các bước giải " + title)
        };
        for (var i = 0; i < checklist.Length; i++)
        {
            f.Add(($"Checklists[{i}].Criterion", checklist[i].Criterion));
            f.Add(($"Checklists[{i}].Points", checklist[i].Points));
        }
        return f;
    }

    public static readonly (string, string)[] TenPoints = [("Định dạng đúng", "2"), ("Nội dung đủ", "8")];

    /// <summary>Creates an exercise through the form; returns its id.</summary>
    public static async Task<int> CreateAsync(AppFixture app, AppClient c, string title, OfficeApp kind = OfficeApp.Word, int? topicId = null,
        byte[]? starter = null, byte[]? sample = null, string area = "Instructor")
    {
        var ext = kind switch { OfficeApp.Excel => ".xlsx", OfficeApp.PowerPoint => ".pptx", _ => ".docx" };
        var f = ExerciseFields(title, kind, topicId ?? TestData.CD01, 10, TenPoints);
        if (starter is not null) f.Add(("StarterFile", ("de-bai" + ext, starter)));
        if (sample is not null) f.Add(("SampleResultFile", ("bai-giai" + ext, sample)));
        var r = await c.PostMultipartAsync($"/{area}/PracticalExercises/Create", TestFiles.Form([.. f]), $"/{area}/PracticalExercises/Create");
        if ((int)r.StatusCode is < 300 or >= 400) throw new InvalidOperationException($"Exercise not created: {(int)r.StatusCode}");
        return await app.DbAsync(db => db.PracticalExercises.Where(e => e.Title == title).Select(e => e.Id).FirstAsync());
    }

    /// <summary>Practice set with the exercise assigned to the class (directly in the database).</summary>
    public static Task<int> AssignAsync(AppFixture app, int classId, int exerciseId, string instructor, DateTime? openAt = null, DateTime? dueAt = null,
        SolutionOpenMode mode = SolutionOpenMode.AfterGraded, DateTime? solutionOpenAt = null) =>
        app.DbAsync(async db =>
        {
            var set = new PracticeSet { Title = "Đề giao " + Guid.NewGuid().ToString("N")[..8], CreatedById = TestData.Id(instructor) };
            set.Items.Add(new PracticeSetItem { PracticalExerciseId = exerciseId, DisplayOrder = 1 });
            var a = new PracticeAssignment
            {
                ClassId = classId, OpenAt = openAt ?? DateTime.Now.AddDays(-1), DueAt = dueAt, SolutionMode = mode, SolutionOpenAt = solutionOpenAt,
                AssignedById = TestData.Id(instructor)
            };
            set.Assignments.Add(a);
            db.PracticeSets.Add(set);
            await db.SaveChangesAsync();
            return a.Id;
        });

    public static Task<HttpResponseMessage> SubmitAsync(AppClient c, int exerciseId, string fileName, byte[] bytes) =>
        c.PostMultipartAsync("/PracticalTask/Submit",
            TestFiles.Form(("practicalExerciseId", exerciseId), ("submissionFile", (fileName, bytes))), $"/PracticalTask/Details/{exerciseId}");

    /// <summary>Submits and returns (accepted, message shown after the redirect).</summary>
    public static async Task<(bool Ok, string Message)> TrySubmitAsync(AppClient c, int exerciseId, string fileName, byte[] bytes)
    {
        var r = await SubmitAsync(c, exerciseId, fileName, bytes);
        if ((int)r.StatusCode is < 300 or >= 400) return (false, $"HTTP {(int)r.StatusCode}");
        var page = await c.FollowAsync(r);
        return (FlashExtensions.HasFlashSuccess(page), ClientFlowExtensions.Flash(page));
    }

    public static Task<PracticalSubmission?> SubmissionAsync(AppFixture app, int exerciseId, string learnerId) =>
        app.DbAsync(db => db.PracticalSubmissions.AsNoTracking().Include(s => s.ChecklistScores)
            .FirstOrDefaultAsync(s => s.PracticalExerciseId == exerciseId && s.LearnerId == learnerId));

    public static async Task<List<KeyValuePair<string, string?>>> GradeFieldsAsync(AppFixture app, int submissionId, string feedback,
        params string[] points)
    {
        var s = await app.DbAsync(db => db.PracticalSubmissions.AsNoTracking().Include(x => x.PracticalExercise).ThenInclude(e => e.Checklists)
            .FirstAsync(x => x.Id == submissionId));
        var f = new List<KeyValuePair<string, string?>>
        {
            new("SubmissionId", submissionId.ToString()), new("PracticalExerciseId", s.PracticalExerciseId.ToString()),
            new("InstructorFeedback", feedback)
        };
        var i = 0;
        foreach (var c in s.PracticalExercise.Checklists.OrderBy(x => x.OrderIndex))
        {
            f.Add(new($"ChecklistScores[{i}].ChecklistId", c.Id.ToString()));
            f.Add(new($"ChecklistScores[{i}].AwardedPoints", points[i]));
            f.Add(new($"ChecklistScores[{i}].Note", "Nhận xét tiêu chí " + (i + 1)));
            i++;
        }
        return f;
    }
}

/// <summary>M11 - Bài thực hành, nộp file, chấm checklist.</summary>
[Trait("Module", "M11")]
public class M11_PracticalTests(AppFixture app) : TestBase(app)
{
    /// <summary>A new learner of L01 (practice set "Đề luyện tập L01": Word / PowerPoint / Excel, due in 7 days).</summary>
    private async Task<(string Name, string Id, AppClient Client)> LearnerAsync()
    {
        var name = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, name);
        return (name, await UserIdAsync(name), await As(name));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_001_SeedCounts()
    {
        var admin = TestData.Id(TestData.Admin);
        var counts = await Db(db => db.PracticalExercises.Where(e => e.CreatedById == admin).GroupBy(e => e.OfficeApp)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count));
        Assert.Equal(50, counts.GetValueOrDefault(OfficeApp.Word));
        Assert.Equal(50, counts.GetValueOrDefault(OfficeApp.PowerPoint));
        Assert.Equal(50, counts.GetValueOrDefault(OfficeApp.Excel));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_002_CreateExercisePerType()
    {
        var gv = await As(TestData.Gv01);
        foreach (var (kind, file) in new[] { (OfficeApp.Word, TestFiles.Docx()), (OfficeApp.PowerPoint, TestFiles.Pptx()), (OfficeApp.Excel, TestFiles.Xlsx()) })
        {
            var title = Unique($"PB002 {kind} ");
            var id = await Practical.CreateAsync(App, gv, title, kind, starter: file, sample: file);
            var e = await Db(db => db.PracticalExercises.AsNoTracking().Include(x => x.Checklists).FirstAsync(x => x.Id == id));
            Assert.Equal(kind, e.OfficeApp);
            Assert.Equal(10, e.MaxScore);
            Assert.Equal(2, e.Checklists.Count);
            Assert.NotNull(e.StarterFilePath);
            Assert.NotNull(e.SampleResultFilePath);
        }
        // time limit and deadline belong to the assignment of the practice set (OpenAt / DueAt)
        var f = new[] { ("Assign.ClassId", (object)TestData.L01), ("Assign.OpenAt", DateTime.Now.ToString("yyyy-MM-ddTHH:mm")),
            ("Assign.DueAt", DateTime.Now.AddDays(5).ToString("yyyy-MM-ddTHH:mm")), ("Assign.SolutionMode", "AfterDue") };
        var setTitle = Unique("PB002 Bộ đề ");
        await gv.PostFormAsync("/Instructor/PracticeSets/Create",
            new List<KeyValuePair<string, string?>> { new("Title", setTitle), new("ExerciseIds", TestData.PeWord.ToString()) }, tokenFrom: "/Instructor/PracticeSets/Create");
        var setId = await Db(db => db.PracticeSets.Where(s => s.Title == setTitle).Select(s => s.Id).FirstAsync());
        AssertRedirect(await gv.PostMultipartAsync($"/Instructor/PracticeSets/Assign/{setId}", TestFiles.Form(f), $"/Instructor/PracticeSets/Details/{setId}"));
        Assert.True(await Db(db => db.PracticeAssignments.AnyAsync(a => a.PracticeSetId == setId && a.ClassId == TestData.L01 && a.DueAt != null)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_003_MaxScoreZero()
    {
        var title = Unique("PB003 ");
        var r = await (await As(TestData.Gv01)).PostMultipartAsync("/Instructor/PracticalExercises/Create",
            TestFiles.Form([.. Practical.ExerciseFields(title, OfficeApp.Word, TestData.CD01, 0, ("Tiêu chí", "0"))]), "/Instructor/PracticalExercises/Create");
        await AssertFormRejectedAsync(r);
        Assert.False(await Db(db => db.PracticalExercises.AnyAsync(e => e.Title == title)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_004_ChecklistTotal()
    {
        var gv = await As(TestData.Gv01);
        var eleven = Unique("PB004 tổng 11 ");
        await AssertFormRejectedAsync(await gv.PostMultipartAsync("/Instructor/PracticalExercises/Create",
            TestFiles.Form([.. Practical.ExerciseFields(eleven, OfficeApp.Word, TestData.CD01, 10, ("A", "3"), ("B", "8"))]), "/Instructor/PracticalExercises/Create"),
            "phải bằng điểm tối đa");
        var ten = Unique("PB004 tổng 10 ");
        AssertRedirect(await gv.PostMultipartAsync("/Instructor/PracticalExercises/Create",
            TestFiles.Form([.. Practical.ExerciseFields(ten, OfficeApp.Word, TestData.CD01, 10, ("A", "2"), ("B", "8"))]), "/Instructor/PracticalExercises/Create"));
        Assert.False(await Db(db => db.PracticalExercises.AnyAsync(e => e.Title == eleven)));
        Assert.True(await Db(db => db.PracticalExercises.AnyAsync(e => e.Title == ten)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_005_NegativeCriterion()
    {
        var title = Unique("PB005 ");
        AssertNotAccepted(await (await As(TestData.Gv01)).PostMultipartAsync("/Instructor/PracticalExercises/Create",
            TestFiles.Form([.. Practical.ExerciseFields(title, OfficeApp.Word, TestData.CD01, 10, ("A", "-1"), ("B", "11"))]), "/Instructor/PracticalExercises/Create"));
        Assert.False(await Db(db => db.PracticalExercises.AnyAsync(e => e.Title == title)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_006_FilterByType()
    {
        var doc = AppClient.Parse(await (await As(TestData.Admin)).GetHtmlAsync("/Admin/PracticalExercises?app=Excel"));
        var rows = doc.QuerySelectorAll("table tbody tr").Select(r => r.TextContent).ToList();
        Assert.NotEmpty(rows);
        Assert.All(rows, r => Assert.Contains("Excel", r));
        Assert.DoesNotContain(rows, r => r.Contains("PowerPoint"));
        Assert.NotNull(doc.QuerySelector(".pagination"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_007_DownloadStarterFile()
    {
        var file = TestFiles.Docx();
        var id = await Practical.CreateAsync(App, await As(TestData.Gv01), Unique("PB007 "), starter: file);
        await Practical.AssignAsync(App, TestData.L01, id, TestData.Gv01, dueAt: DateTime.Now.AddDays(3));
        var hv = await As(TestData.Hv01);
        var doc = AppClient.Parse(await hv.GetHtmlAsync($"/PracticalTask/Details/{id}"));
        var link = doc.QuerySelector("a[download]")?.GetAttribute("href");
        Assert.NotNull(link);
        var r = await hv.GetAsync(link!);
        await AssertOkAsync(r);
        Assert.Equal(file, await r.Content.ReadAsByteArrayAsync());
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_008_StarterFileWithoutRights()
    {
        var gv = await As(TestData.Gv01);
        var notAssigned = await Practical.CreateAsync(App, gv, Unique("PB008 chưa giao "), starter: TestFiles.Docx());
        var l01Only = await Practical.CreateAsync(App, gv, Unique("PB008 chỉ L01 "), starter: TestFiles.Docx());
        await Practical.AssignAsync(App, TestData.L01, l01Only, TestData.Gv01);
        var paths = await Db(db => db.PracticalExercises.Where(e => e.Id == notAssigned || e.Id == l01Only)
            .ToDictionaryAsync(e => e.Id, e => e.StarterFilePath!));
        var hv01 = await (await As(TestData.Hv01)).GetAsync(paths[notAssigned]);
        var hv03 = await (await As(TestData.Hv03)).GetAsync(paths[l01Only]);
        Assert.True(hv01.IsBlocked(), $"hv01 downloaded the starter file of an exercise not assigned to them: {(int)hv01.StatusCode} {paths[notAssigned]}");
        Assert.True(hv03.IsBlocked(), $"hv03 downloaded the starter file of an L01 exercise: {(int)hv03.StatusCode}");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_009_SubmitRightFormats()
    {
        var (_, id, hv) = await LearnerAsync();
        foreach (var (exercise, name, bytes) in new[] { (TestData.PeWord, "ok.docx", TestFiles.Docx()), (TestData.PePpt, "ok.pptx", TestFiles.Pptx()),
                     (TestData.PeExcel, "ok.xlsx", TestFiles.Xlsx()) })
        {
            var (ok, message) = await Practical.TrySubmitAsync(hv, exercise, name, bytes);
            Assert.True(ok, $"{name}: {message}");
            var s = await Practical.SubmissionAsync(App, exercise, id);
            Assert.NotNull(s);
            Assert.Equal(SubmissionStatus.Submitted, s!.Status);
            Assert.True(s.SubmittedAt > DateTime.UtcNow.AddMinutes(-5));
            Assert.Equal(name, s.OriginalFileName);
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_010_WrongFormat()
    {
        var (_, id, hv) = await LearnerAsync();
        var xlsx = await Practical.TrySubmitAsync(hv, TestData.PeWord, "ok.xlsx", TestFiles.Xlsx());
        var afterXlsx = await Practical.SubmissionAsync(App, TestData.PeWord, id);
        var pdf = await Practical.TrySubmitAsync(hv, TestData.PePpt, "bai.pdf", TestFiles.Pdf());
        var afterPdf = await Practical.SubmissionAsync(App, TestData.PePpt, id);
        Assert.False(xlsx.Ok, "an .xlsx file was accepted for a Word exercise");
        Assert.Null(afterXlsx);
        Assert.False(pdf.Ok, "a .pdf file was accepted");
        Assert.Null(afterPdf);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_011_SizeLimit()
    {
        var (_, id, hv) = await LearnerAsync();
        var exact = await Practical.TrySubmitAsync(hv, TestData.PeWord, "20mb.docx", TestFiles.DocxOfSize(20 * 1024 * 1024));
        Assert.True(exact.Ok, exact.Message);
        var (_, id2, hv2) = await LearnerAsync();
        var over = await Practical.TrySubmitAsync(hv2, TestData.PeWord, "20mb1.docx", TestFiles.DocxOfSize(20 * 1024 * 1024 + 1));
        Assert.False(over.Ok);
        Assert.Contains("20MB", over.Message.Replace(" ", ""));
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PeWord, id2));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_012_RenamedFile()
    {
        var (_, id, hv) = await LearnerAsync();
        var (ok, _) = await Practical.TrySubmitAsync(hv, TestData.PeWord, "fake.docx", TestFiles.Exe());
        Assert.False(ok);
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PeWord, id));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_PB_013_EmptyFile()
    {
        var (_, id, hv) = await LearnerAsync();
        var (ok, _) = await Practical.TrySubmitAsync(hv, TestData.PeWord, "empty.docx", []);
        Assert.False(ok);
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PeWord, id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_014_DangerousFileName()
    {
        foreach (var name in new[] { "../../hack.docx", "Bài làm #1 (cuối) & 'ký tự'.docx" })
        {
            var (_, id, hv) = await LearnerAsync();
            var bytes = TestFiles.Docx();
            var (ok, message) = await Practical.TrySubmitAsync(hv, TestData.PeWord, name, bytes);
            Assert.True(ok, message);
            var s = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
            Assert.DoesNotContain("..", s.FilePath);
            Assert.DoesNotContain("hack", s.FilePath);
            Assert.Matches("^/uploads/submissions/[0-9a-f]{32}\\.docx$", s.FilePath!);
            var root = Path.GetFullPath(Path.Combine(AppFixture.WebProjectDir(), "App_Data"));
            var full = Path.GetFullPath(Path.Combine(root, s.FilePath.TrimStart('/')));
            Assert.StartsWith(root, full);
            Assert.True(File.Exists(full));
            var download = await hv.GetAsync($"/PracticalTask/MyFile/{TestData.PeWord}");
            await AssertOkAsync(download);
            Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_015_DeadlineBoundary()
    {
        using var clock = Clock.Use();
        var early = await NewUserAsync();
        var late = await NewUserAsync();
        var classId = await NewClassAsync(TestData.Gv01, false, early, late);
        var t = DateTime.Today.AddDays(2).AddHours(17); // deadline T
        await Practical.AssignAsync(App, classId, TestData.PeWord, TestData.Gv01, dueAt: t);
        // 1) T - 1 minute
        Clock.SetLocalNow(t.AddMinutes(-1));
        var (ok, message) = await Practical.TrySubmitAsync(await As(early), TestData.PeWord, "ok.docx", TestFiles.Docx());
        Assert.True(ok, message);
        // 2) T + 1 minute
        Clock.SetLocalNow(t.AddMinutes(1));
        var after = await Practical.TrySubmitAsync(await As(late), TestData.PeWord, "ok.docx", TestFiles.Docx());
        Assert.False(after.Ok);
        Assert.Contains("hạn", after.Message);
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PeWord, await UserIdAsync(late)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_016_Resubmit()
    {
        var (_, id, hv) = await LearnerAsync();
        Assert.True((await Practical.TrySubmitAsync(hv, TestData.PeWord, "ban1.docx", TestFiles.Docx())).Ok);
        var first = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
        Assert.True((await Practical.TrySubmitAsync(hv, TestData.PeWord, "ban2.docx", TestFiles.Docx())).Ok);
        var latest = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
        Assert.Equal("ban2.docx", latest.OriginalFileName);
        // 2) graded -> blocked
        await Db(async db =>
        {
            var s = await db.PracticalSubmissions.FirstAsync(x => x.Id == latest.Id);
            s.Status = SubmissionStatus.Graded; s.TotalScore = 8;
            return await db.SaveChangesAsync();
        });
        Assert.False((await Practical.TrySubmitAsync(hv, TestData.PeWord, "ban3.docx", TestFiles.Docx())).Ok);
        Assert.Equal("ban2.docx", (await Practical.SubmissionAsync(App, TestData.PeWord, id))!.OriginalFileName);
        // 1) history of the old version
        var root = Path.Combine(AppFixture.WebProjectDir(), "App_Data");
        var count = await Db(db => db.PracticalSubmissions.CountAsync(s => s.PracticalExerciseId == TestData.PeWord && s.LearnerId == id));
        Assert.True(count > 1 || File.Exists(Path.Combine(root, first.FilePath!.TrimStart('/'))), "the first version is gone (no submission history)");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_017_CannotDownloadOthersSubmission()
    {
        var (_, hv02Id, hv02) = await LearnerAsync();
        var secret = TestFiles.DocxOfSize(4321);
        Assert.True((await Practical.TrySubmitAsync(hv02, TestData.PeExcel, "cua-hv02.xlsx", TestFiles.Xlsx())).Ok);
        Assert.True((await Practical.TrySubmitAsync(hv02, TestData.PeWord, "cua-hv02.docx", secret)).Ok);
        var s = (await Practical.SubmissionAsync(App, TestData.PeWord, hv02Id))!;
        var (_, _, hv01) = await LearnerAsync();
        foreach (var url in new[] { $"/PracticalTask/MyFile/{TestData.PeWord}", $"/PracticalTask/MyFile/{s.Id}", $"/Instructor/PracticalExercises/SubmissionFile/{s.Id}",
                     $"/App_Data{s.FilePath}", s.FilePath! })
        {
            var r = await hv01.GetAsync(url);
            var body = r.IsSuccessStatusCode ? await r.Content.ReadAsByteArrayAsync() : [];
            Assert.False(body.SequenceEqual(secret), $"hv01 got hv02's file via {url}");
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_018_GradeWithChecklist()
    {
        var (_, id, hv) = await LearnerAsync();
        await Practical.TrySubmitAsync(hv, TestData.PeWord, "bai.docx", TestFiles.Docx());
        var s = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
        var gv = await As(TestData.Gv01);
        var r = await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{s.Id}", await Practical.GradeFieldsAsync(App, s.Id, "Làm tốt", "1.5", "6"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{s.Id}");
        AssertRedirect(r);
        var graded = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
        Assert.Equal(SubmissionStatus.Graded, graded.Status);
        Assert.Equal(7.5m, graded.TotalScore);
        Assert.Equal(2, graded.ChecklistScores.Count);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_019_CriterionPointsOutOfRange()
    {
        var (_, id, hv) = await LearnerAsync();
        await Practical.TrySubmitAsync(hv, TestData.PeWord, "bai.docx", TestFiles.Docx());
        var s = (await Practical.SubmissionAsync(App, TestData.PeWord, id))!;
        var gv = await As(TestData.Gv01);
        foreach (var p in new[] { "2.5", "-0.5" })
        {
            var r = await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{s.Id}", await Practical.GradeFieldsAsync(App, s.Id, "x", p, "5"),
                tokenFrom: $"/Instructor/PracticalExercises/Grade/{s.Id}");
            await AssertFormRejectedAsync(r);
        }
        Assert.Equal(SubmissionStatus.Submitted, (await Practical.SubmissionAsync(App, TestData.PeWord, id))!.Status);
    }

    [Fact(Skip = "Blocked – chưa triển khai: SubmissionStatus chỉ có Submitted/Graded, không có trạng thái Returned for Resubmission"), Trait("Priority", "P2")]
    public void TC_PB_020_ReturnForResubmission() { }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_021_GradeOtherInstructorsClass()
    {
        var hv03 = await As(TestData.Hv03);
        await Practical.TrySubmitAsync(hv03, TestData.PeL02, "hv03.docx", TestFiles.Docx());
        var s = (await Practical.SubmissionAsync(App, TestData.PeL02, TestData.Id(TestData.Hv03)))!;
        var gv01 = await As(TestData.Gv01);
        AssertBlocked(await gv01.GetAsync($"/Instructor/PracticalExercises/Grade/{s.Id}"));
        var fields = await Practical.GradeFieldsAsync(App, s.Id, "gv01 chấm trộm", "2", "8");
        var r = await gv01.PostFormAsync($"/Instructor/PracticalExercises/Grade/{s.Id}", fields, tokenFrom: "/Instructor/PracticalExercises");
        AssertBlocked(r);
        Assert.NotEqual(SubmissionStatus.Graded, (await Practical.SubmissionAsync(App, TestData.PeL02, TestData.Id(TestData.Hv03)))!.Status);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_022_LearnerSeesScoreAndFeedback()
    {
        var (_, id, hv) = await LearnerAsync();
        await Practical.TrySubmitAsync(hv, TestData.PeExcel, "bai.xlsx", TestFiles.Xlsx());
        Assert.Contains("chờ chấm", Text(await hv.GetHtmlAsync($"/PracticalTask/Details/{TestData.PeExcel}")));
        var s = (await Practical.SubmissionAsync(App, TestData.PeExcel, id))!;
        var gv = await As(TestData.Gv01);
        await gv.PostFormAsync($"/Instructor/PracticalExercises/Grade/{s.Id}", await Practical.GradeFieldsAsync(App, s.Id, "Cần chú ý công thức SUM", "2", "5"),
            tokenFrom: $"/Instructor/PracticalExercises/Grade/{s.Id}");
        var after = Text(await hv.GetHtmlAsync($"/PracticalTask/Details/{TestData.PeExcel}"));
        Assert.Contains("Cần chú ý công thức SUM", after);
        Assert.Contains("Nhận xét tiêu chí 2", after);
        Assert.Matches("7(\\.0+)?\\s*/\\s*10", after);
    }

    private async Task<(AppClient Learner, string Name, int Id)> TimedExerciseAsync()
    {
        var gv = await As(TestData.Gv01);
        var title = Unique("PB023 Có giờ ");
        var fields = Practical.ExerciseFields(title, OfficeApp.Word, TestData.CD01, 10, Practical.TenPoints);
        fields.Add(("TimeLimitMinutes", 30));
        fields.Add(("StarterFile", ("de.docx", TestFiles.Docx())));
        AssertRedirect(await gv.PostMultipartAsync("/Instructor/PracticalExercises/Create", TestFiles.Form([.. fields]), "/Instructor/PracticalExercises/Create"));
        var id = await Db(db => db.PracticalExercises.Where(e => e.Title == title && e.TimeLimitMinutes == 30).Select(e => e.Id).SingleAsync());
        var hv = await NewUserAsync();
        await Practical.AssignAsync(App, await NewClassAsync(TestData.Gv01, false, hv), id, TestData.Gv01, dueAt: DateTime.Now.AddDays(5));
        return (await As(hv), hv, id);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PB_023_TimeLimitStartsAndExpires()
    {
        using var _ = Clock.Use();
        var (c, name, id) = await TimedExerciseAsync();
        var userId = await UserIdAsync(name);
        Task<int> Saved() => Db(db => db.PracticalSubmissions.CountAsync(s => s.PracticalExerciseId == id && s.LearnerId == userId));

        // Not started: no starter file, no submission.
        Assert.NotEqual(System.Net.HttpStatusCode.OK, (await c.GetAsync($"/PracticalTask/Starter/{id}")).StatusCode);
        await Practical.SubmitAsync(c, id, "bai.docx", TestFiles.Docx());
        Assert.Equal(0, await Saved());

        AssertRedirect(await c.PostFormAsync($"/PracticalTask/Start/{id}", tokenFrom: $"/PracticalTask/Details/{id}"));
        await AssertOkAsync(await c.GetAsync($"/PracticalTask/Starter/{id}"));
        Clock.Advance(TimeSpan.FromMinutes(29));
        await c.PostFormAsync($"/PracticalTask/Start/{id}", tokenFrom: $"/PracticalTask/Details/{id}"); // starting again does not reset the clock
        Clock.Advance(TimeSpan.FromMinutes(3));
        await Practical.SubmitAsync(c, id, "bai.docx", TestFiles.Docx());
        Assert.Equal(0, await Saved());

        // The instructor of the exercise can give the time again; another instructor cannot.
        var form = new Dictionary<string, string> { ["learnerId"] = userId };
        AssertBlocked(await (await As(TestData.Gv03)).PostFormAsync($"/Instructor/PracticalExercises/ResetTime/{id}", form, tokenFrom: "/Instructor/PracticalExercises"));
        AssertRedirect(await (await As(TestData.Gv01)).PostFormAsync($"/Instructor/PracticalExercises/ResetTime/{id}", form, tokenFrom: $"/Instructor/PracticalExercises/Submissions/{id}"));
        await c.PostFormAsync($"/PracticalTask/Start/{id}", tokenFrom: $"/PracticalTask/Details/{id}");
        await Practical.SubmitAsync(c, id, "bai.docx", TestFiles.Docx());
        Assert.Equal(1, await Saved());
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_024_EveryBankExerciseHasAStarterFile()
    {
        var bank = await Db(db => db.PracticalExercises.Where(e => e.StarterFilePath!.StartsWith("/uploads/starters/bank/"))
            .Select(e => new { e.Title, e.StarterFilePath, e.TimeLimitMinutes }).ToListAsync());
        Assert.Equal(150, bank.Count);
        Assert.All(bank, e => Assert.NotNull(e.TimeLimitMinutes));
        var root = (Microsoft.AspNetCore.Hosting.IWebHostEnvironment)App.Factory.Services.GetService(typeof(Microsoft.AspNetCore.Hosting.IWebHostEnvironment))!;
        Assert.All(bank, e =>
        {
            var path = AppliedInformaticsTraining.Web.Helpers.FileUploadHelper.ResolvePath(e.StarterFilePath, AppliedInformaticsTraining.Web.Helpers.FileUploadHelper.PrivateRoot(root));
            Assert.True(File.Exists(path), e.Title);
            using var zip = System.IO.Compression.ZipFile.OpenRead(path!); // .docx, .xlsx, .pptx and .zip are all zip files
            Assert.NotEmpty(zip.Entries);
        });
    }

    [Theory, Trait("Priority", "P2")]
    [InlineData(OfficeApp.Word, "word-2.docx", "WordToc", null, true)]
    [InlineData(OfficeApp.Word, "word-3.docx", "WordToc", null, false)]
    [InlineData(OfficeApp.Word, "word-3.docx", "WordTables", "3", true)]
    [InlineData(OfficeApp.Word, "word-3.docx", "WordTables", "4", false)]
    [InlineData(OfficeApp.Word, "word-2.docx", "WordFootnotes", "1", true)]
    [InlineData(OfficeApp.Word, "word-4.docx", "WordImages", "1", true)]
    [InlineData(OfficeApp.Word, "word-2.docx", "WordImages", "1", false)]
    [InlineData(OfficeApp.PowerPoint, "ppt-3.pptx", "PptSlides", "6", true)]
    [InlineData(OfficeApp.PowerPoint, "ppt-3.pptx", "PptCharts", "1", true)]
    [InlineData(OfficeApp.PowerPoint, "ppt-1.pptx", "PptCharts", "1", false)]
    [InlineData(OfficeApp.PowerPoint, "ppt-4.pptx", "PptTransitions", null, true)]
    [InlineData(OfficeApp.PowerPoint, "ppt-3.pptx", "PptTransitions", null, false)]
    [InlineData(OfficeApp.PowerPoint, "ppt-4.pptx", "PptAnimations", "3", true)]
    public void TC_PB_025_WordAndPowerPointRules(OfficeApp kind, string file, string rule, string? value, bool expected)
    {
        var path = Path.Combine(AppFixture.WebProjectDir(), "..", "AppliedInformaticsTraining.Tests", "OfficeExamSolutions", file);
        var (results, error) = AppliedInformaticsTraining.Web.OfficeExams.OfficeRules.Check(path, kind,
            [new GradingChecklist { Id = 1, Criterion = rule, Points = 1, CheckRule = rule, ExpectedValue = value }]);
        Assert.Null(error);
        Assert.Equal(expected, Assert.Single(results).Passed);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PB_026_InstructorRuleGivesScoreReport()
    {
        var gv = await As(TestData.Gv01);
        var title = Unique("PB026 Tự chấm Word ");
        List<(string, object)> Fields(string rule, string value)
        {
            var f = Practical.ExerciseFields(title, OfficeApp.Word, TestData.CD01, 10, ("Có 3 bảng", "6"), ("Có mục lục", "4"));
            f.AddRange([("Checklists[0].CheckRule", rule), ("Checklists[0].ExpectedValue", value), ("Checklists[1].CheckRule", "WordToc")]);
            return f;
        }
        Task<HttpResponseMessage> Create(string rule, string value) =>
            gv.PostMultipartAsync("/Instructor/PracticalExercises/Create", TestFiles.Form([.. Fields(rule, value)]), "/Instructor/PracticalExercises/Create");
        AssertNotAccepted(await Create("WordTables", "nhiều"));
        AssertNotAccepted(await Create("PptSlides", "3"));
        AssertRedirect(await Create("WordTables", "3"));
        var id = await Db(db => db.PracticalExercises.Where(e => e.Title == title).Select(e => e.Id).SingleAsync());

        var hv = await NewUserAsync();
        await Practical.AssignAsync(App, await NewClassAsync(TestData.Gv01, false, hv), id, TestData.Gv01, dueAt: DateTime.Now.AddDays(5));
        var c = await As(hv);
        var file = await File.ReadAllBytesAsync(Path.Combine(AppFixture.WebProjectDir(), "..", "AppliedInformaticsTraining.Tests", "OfficeExamSolutions", "word-3.docx"));
        await Practical.SubmitAsync(c, id, "bai.docx", file);
        var page = Text(await c.GetHtmlAsync($"/PracticalTask/Details/{id}"));
        Assert.Contains("Có 3 bảng", page);
        var submission = await Db(db => db.PracticalSubmissions.Where(s => s.PracticalExerciseId == id).Select(s => s.Id).SingleAsync());
        var grade = await gv.GetAsync($"/Instructor/PracticalExercises/Grade/{submission}");
        await AssertOkAsync(grade);
    }
}

/// <summary>M12 - Bài giải tham khảo (PracticalTask/Sample, SolutionOpenMode).</summary>
[Trait("Module", "M12")]
public class M12_SolutionTests(AppFixture app) : TestBase(app)
{
    private async Task<(int ExerciseId, byte[] Sample)> ExerciseWithSampleAsync(string title)
    {
        var sample = TestFiles.DocxOfSize(5555);
        return (await Practical.CreateAsync(App, await As(TestData.Gv01), Unique(title), sample: sample), sample);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_001_UploadSolution()
    {
        var gv = await As(TestData.Gv01);
        var id = await Practical.CreateAsync(App, gv, Unique("SOL001 "));
        await Practical.AssignAsync(App, TestData.L01, id, TestData.Gv01);
        var e = await Db(db => db.PracticalExercises.AsNoTracking().FirstAsync(x => x.Id == id));
        var f = Practical.ExerciseFields(e.Title, OfficeApp.Word, TestData.CD01, 10, Practical.TenPoints);
        f.Add(("Id", id));
        f.Add(("SampleResultFile", ("bai-giai.docx", TestFiles.Docx())));
        AssertRedirect(await gv.PostMultipartAsync($"/Instructor/PracticalExercises/Edit/{id}", TestFiles.Form([.. f]), $"/Instructor/PracticalExercises/Edit/{id}"));
        Assert.NotNull(await Db(db => db.PracticalExercises.Where(x => x.Id == id).Select(x => x.SampleResultFilePath).FirstAsync()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_002_UploadForOtherClass()
    {
        var gv = await As(TestData.Gv01);
        var f = Practical.ExerciseFields("PE Word L02", OfficeApp.Word, TestData.CD01, 10, Practical.TenPoints);
        f.Add(("Id", TestData.PeL02));
        f.Add(("SampleResultFile", ("bai-giai.docx", TestFiles.Docx())));
        var r = await gv.PostMultipartAsync($"/Instructor/PracticalExercises/Edit/{TestData.PeL02}", TestFiles.Form([.. f]), "/Instructor/PracticalExercises");
        AssertBlocked(r);
        Assert.Null(await Db(db => db.PracticalExercises.Where(x => x.Id == TestData.PeL02).Select(x => x.SampleResultFilePath).FirstAsync()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_003_DownloadOpenedSolution()
    {
        var (id, sample) = await ExerciseWithSampleAsync("SOL003 ");
        var learner = await NewUserAsync();
        await Practical.AssignAsync(App, await NewClassAsync(TestData.Gv01, false, learner), id, TestData.Gv01, mode: SolutionOpenMode.Immediately);
        var r = await (await As(learner)).GetAsync($"/PracticalTask/Sample/{id}");
        await AssertOkAsync(r);
        Assert.Equal(sample, await r.Content.ReadAsByteArrayAsync());
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_004_BeforeOpeningTime()
    {
        var (id, sample) = await ExerciseWithSampleAsync("SOL004 ");
        var learner = await NewUserAsync();
        await Practical.AssignAsync(App, await NewClassAsync(TestData.Gv01, false, learner), id, TestData.Gv01,
            mode: SolutionOpenMode.FromDate, solutionOpenAt: DateTime.Now.AddDays(2));
        var hv = await As(learner);
        var page = AppClient.Parse(await hv.GetHtmlAsync($"/PracticalTask/Details/{id}"));
        Assert.Null(page.QuerySelector($"a[href='/PracticalTask/Sample/{id}']"));
        AssertBlocked(await hv.GetAsync($"/PracticalTask/Sample/{id}"));
        var path = await Db(db => db.PracticalExercises.Where(x => x.Id == id).Select(x => x.SampleResultFilePath!).FirstAsync());
        foreach (var url in new[] { path, "/App_Data" + path })
        {
            var r = await hv.GetAsync(url);
            Assert.False(r.IsSuccessStatusCode && (await r.Content.ReadAsByteArrayAsync()).SequenceEqual(sample), url);
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_005_OtherClassLearner()
    {
        var (id, _) = await ExerciseWithSampleAsync("SOL005 ");
        await Practical.AssignAsync(App, TestData.L01, id, TestData.Gv01, mode: SolutionOpenMode.Immediately);
        AssertBlocked(await (await As(TestData.Hv03)).GetAsync($"/PracticalTask/Sample/{id}"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SOL_006_AnonymousAndStaticPath()
    {
        var (id, sample) = await ExerciseWithSampleAsync("SOL006 ");
        await Practical.AssignAsync(App, TestData.L01, id, TestData.Gv01, mode: SolutionOpenMode.Immediately);
        var anon = Anonymous();
        AssertBlocked(await anon.GetAsync($"/PracticalTask/Sample/{id}"));
        var path = await Db(db => db.PracticalExercises.Where(x => x.Id == id).Select(x => x.SampleResultFilePath!).FirstAsync());
        Assert.False(File.Exists(Path.Combine(AppFixture.WebProjectDir(), "wwwroot", path.TrimStart('/'))), "the solution is stored under wwwroot");
        foreach (var url in new[] { path, "/App_Data" + path })
        {
            var r = await anon.GetAsync(url);
            Assert.False(r.IsSuccessStatusCode && (await r.Content.ReadAsByteArrayAsync()).SequenceEqual(sample), url);
        }
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SOL_007_OpensAfterDeadline()
    {
        using var clock = Clock.Use();
        var (id, sample) = await ExerciseWithSampleAsync("SOL007 ");
        var learner = await NewUserAsync();
        var due = DateTime.Today.AddDays(2).AddHours(17);
        await Practical.AssignAsync(App, await NewClassAsync(TestData.Gv01, false, learner), id, TestData.Gv01, dueAt: due,
            mode: SolutionOpenMode.AfterDue);
        // 1) deadline - 1 minute
        Clock.SetLocalNow(due.AddMinutes(-1));
        AssertBlocked(await (await As(learner)).GetAsync($"/PracticalTask/Sample/{id}"));
        // 2) deadline + 1 minute
        Clock.SetLocalNow(due.AddMinutes(1));
        var r = await (await As(learner)).GetAsync($"/PracticalTask/Sample/{id}");
        await AssertOkAsync(r);
        Assert.Equal(sample, await r.Content.ReadAsByteArrayAsync());
    }
}
/// <summary>M13 - Khóa lớp học (ClassLockMode, ClassLockRules).</summary>
[Trait("Module", "M13")]
public class M13_ClassLockTests(AppFixture app) : TestBase(app)
{
    private Task<int> ExamForClassAsync(int classId) => Db(async db =>
    {
        var e = new Exam
        {
            Title = Unique("Đề khoá lớp "), DurationMinutes = 15, QuestionCount = 3, PassScore = 50, Status = ExamStatus.Published, IsPublished = true,
            CreatedById = TestData.Id(TestData.Gv01), SelectionMode = ExamSelectionMode.Random
        };
        e.Rules.Add(new ExamTopicRule { TopicId = TestData.CD01, QuestionCount = 3 });
        e.Classes.Add(new ExamClass { ClassId = classId, AssignedById = TestData.Id(TestData.Admin) });
        db.Exams.Add(e);
        await db.SaveChangesAsync();
        return e.ExamId;
    });

    private async Task<(int ClassId, string Learner, AppClient Client)> ActiveClassAsync()
    {
        var learner = await NewUserAsync();
        var classId = await NewClassAsync(TestData.Gv01, false, learner);
        await Practical.AssignAsync(App, classId, TestData.PeWord, TestData.Gv01, dueAt: DateTime.Now.AddDays(5));
        return (classId, learner, await As(learner));
    }

    private static Task<HttpResponseMessage> SetLockAsync(AppClient c, string area, int classId, string mode, string reason = "Khoá kiểm thử") =>
        c.PostFormAsync($"/{area}/Classes/SetLock/{classId}", new { mode, reason }, tokenFrom: $"/{area}/Classes/Details/{classId}");

    [Fact, Trait("Priority", "P1")]
    public async Task TC_LOCK_001_EndedClassLocked()
    {
        var c = await Db(db => db.Classes.AsNoTracking().FirstAsync(x => x.ClassId == TestData.L03));
        Assert.True(c.IsLockedOn(DateTime.Today));
        Assert.Contains("Đã kết thúc (khoá)", Text(await (await As(TestData.Admin)).GetHtmlAsync($"/Admin/Classes/Details/{TestData.L03}")));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_LOCK_002_LockAtMidnight()
    {
        using var clock = Clock.Use();
        var learner = await NewUserAsync();
        var classId = await NewClassAsync(TestData.Gv01, false, learner);
        var d = DateTime.Today.AddDays(1); // the class ends on day D
        await Db(async db =>
        {
            var c = await db.Classes.FirstAsync(x => x.ClassId == classId);
            c.EndDate = d;
            return await db.SaveChangesAsync();
        });
        await Practical.AssignAsync(App, classId, TestData.PeWord, TestData.Gv01, dueAt: d.AddDays(10));
        // 1) 23:59 of day D (Vietnam time = the machine's time zone): still open
        Clock.SetLocalNow(d.AddHours(23).AddMinutes(59));
        var (ok, message) = await Practical.TrySubmitAsync(await As(learner), TestData.PeWord, "ban1.docx", TestFiles.Docx());
        Assert.True(ok, message);
        // 2) 00:00 of day D+1: locked
        Clock.SetLocalNow(d.AddDays(1));
        var after = await Practical.TrySubmitAsync(await As(learner), TestData.PeWord, "ban2.docx", TestFiles.Docx());
        Assert.False(after.Ok);
        Assert.Equal("ban1.docx", (await Practical.SubmissionAsync(App, TestData.PeWord, await UserIdAsync(learner)))!.OriginalFileName);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_LOCK_003_LearnerOfLockedClass()
    {
        var learner = await NewUserAsync();
        var ended = await NewClassAsync(TestData.Gv01, true, learner);
        await Practical.AssignAsync(App, ended, TestData.PePpt, TestData.Gv01, openAt: DateTime.Now.AddDays(-30), dueAt: DateTime.Now.AddDays(10));
        var exam = await ExamForClassAsync(ended);
        var hv = await As(learner);
        // 1) old results still visible
        await AssertOkAsync(await hv.GetAsync("/MyClasses"));
        await AssertOkAsync(await hv.GetAsync($"/PracticalTask/Details/{TestData.PePpt}"));
        await AssertOkAsync(await hv.GetAsync("/Examination/History"));
        // 2) no submit form
        var details = AppClient.Parse(await hv.GetHtmlAsync($"/PracticalTask/Details/{TestData.PePpt}"));
        Assert.Null(details.QuerySelector("form[action='/PracticalTask/Submit']"));
        // 3) POST submit
        Assert.False((await Practical.TrySubmitAsync(hv, TestData.PePpt, "ok.pptx", TestFiles.Pptx())).Ok);
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PePpt, await UserIdAsync(learner)));
        // 4) start exam
        await hv.PostFormAsync($"/Examination/Start/{exam}", tokenFrom: "/Examination/History");
        var learnerId = await UserIdAsync(learner);
        Assert.False(await Db(db => db.ExamAttempts.AnyAsync(a => a.ExamId == exam && a.LearnerId == learnerId)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_LOCK_004_AdminLocksClass()
    {
        var (classId, learner, hv) = await ActiveClassAsync();
        AssertRedirect(await SetLockAsync(await As(TestData.Admin), "Admin", classId, "Locked"));
        Assert.Equal(ClassLockMode.Locked, await Db(db => db.Classes.Where(c => c.ClassId == classId).Select(c => c.LockMode).FirstAsync()));
        Assert.False((await Practical.TrySubmitAsync(hv, TestData.PeWord, "ok.docx", TestFiles.Docx())).Ok);
        Assert.Null(await Practical.SubmissionAsync(App, TestData.PeWord, await UserIdAsync(learner)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_LOCK_005_AdminUnlocksClass()
    {
        var (classId, _, hv) = await ActiveClassAsync();
        var admin = await As(TestData.Admin);
        await SetLockAsync(admin, "Admin", classId, "Locked");
        AssertRedirect(await SetLockAsync(admin, "Admin", classId, "Auto", "Mở lại"));
        var (ok, message) = await Practical.TrySubmitAsync(hv, TestData.PeWord, "ok.docx", TestFiles.Docx());
        Assert.True(ok, message);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_LOCK_006_LockKeepsData()
    {
        var (classId, learner, hv) = await ActiveClassAsync();
        var exam = await ExamForClassAsync(classId);
        await ExamHelpers.StartAndSubmitAsync(App, hv, exam, 2);
        await Practical.TrySubmitAsync(hv, TestData.PeWord, "ok.docx", TestFiles.Docx());
        var id = await UserIdAsync(learner);
        Task<(int, int, int, int)> CountAsync() => Db(async db => (
            await db.ExamAttempts.CountAsync(a => a.LearnerId == id),
            await db.PracticalSubmissions.CountAsync(s => s.LearnerId == id),
            await db.LearningActivities.CountAsync(a => a.LearnerId == id),
            await db.ClassEnrollments.CountAsync(e => e.ClassId == classId && !e.IsDeleted)));
        var before = await CountAsync();
        await SetLockAsync(await As(TestData.Admin), "Admin", classId, "Locked");
        Assert.Equal(before, await CountAsync());
        Assert.NotEqual(0, before.Item1);
        Assert.NotEqual(0, before.Item2);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_LOCK_007_InstructorCannotLock()
    {
        var (classId, _, _) = await ActiveClassAsync();
        var r = await SetLockAsync(await As(TestData.Gv01), "Instructor", classId, "Locked");
        Assert.True(r.IsBlocked() || (int)r.StatusCode == 405, $"{(int)r.StatusCode}");
        Assert.Equal(ClassLockMode.Auto, await Db(db => db.Classes.Where(c => c.ClassId == classId).Select(c => c.LockMode).FirstAsync()));
    }
}

/// <summary>M14 - Xóa học viên và đề xuất xóa (RemoveLearner, RequestRemoval, RemovalRequests).</summary>
[Trait("Module", "M14")]
public class M14_RemovalTests(AppFixture app) : TestBase(app)
{
    private async Task<(int ClassId, string Learner, int EnrollmentId)> ClassWithLearnerAsync(string instructor = TestData.Gv01)
    {
        var learner = await NewUserAsync();
        var classId = await NewClassAsync(instructor);
        return (classId, learner, await EnrollDirectAsync(classId, learner));
    }

    /// <summary>Text of the table of current learners (the page also lists removed learners in a separate section).</summary>
    /// <summary>First table of the page, except the history of removed learners ("Người xoá"), which lists them on purpose.</summary>
    private static string LearnerTable(string html) =>
        AppClient.Parse(html).QuerySelectorAll("table.table-ait")
            .FirstOrDefault(t => t.QuerySelector("thead")?.TextContent.Contains("Người xoá") != true)
            ?.QuerySelector("tbody")?.TextContent ?? "";

    private Task<ClassEnrollment> EnrollmentAsync(int id) =>
        Db(db => db.ClassEnrollments.IgnoreQueryFilters().AsNoTracking().FirstAsync(e => e.EnrollmentId == id));

    private static Task<HttpResponseMessage> RemoveAsync(AppClient c, string area, int classId, int enrollmentId, string reason) =>
        c.PostFormAsync($"/{area}/Classes/RemoveLearner/{classId}", new { enrollmentId, reason }, tokenFrom: $"/{area}/Classes/Details/{classId}");

    private static Task<HttpResponseMessage> RequestAsync(AppClient c, int classId, int enrollmentId, string reason) =>
        c.PostFormAsync($"/Instructor/Classes/RequestRemoval/{classId}", new { enrollmentId, reason }, tokenFrom: "/Instructor/Classes");

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_001_AdminRemovesLearner()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        var admin = await As(TestData.Admin);
        var page = AppClient.Parse(await admin.GetHtmlAsync($"/Admin/Classes/Details/{classId}"));
        Assert.NotNull(page.QuerySelector($"form[action*='RemoveLearner'][data-confirm]"));
        AssertRedirect(await RemoveAsync(admin, "Admin", classId, enrollment, "Thêm nhầm lớp"));
        Assert.DoesNotContain(learner, LearnerTable(await admin.GetHtmlAsync($"/Admin/Classes/Details/{classId}")));
    }

    [Fact(Skip = "Not run – cần trình duyệt: nút Hủy của hộp xác nhận (data-confirm, JavaScript) chỉ kiểm được bằng E2E; Playwright chưa được cài"), Trait("Priority", "P2")]
    public void TC_DEL_002_CancelConfirmation() { }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_003_SoftDelete()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        await RemoveAsync(await As(TestData.Admin), "Admin", classId, enrollment, "Thêm nhầm lớp");
        var e = await EnrollmentAsync(enrollment);
        Assert.True(e.IsDeleted);
        Assert.NotNull(e.DeletedAt);
        Assert.Equal(TestData.Id(TestData.Admin), e.DeletedById);
        Assert.Equal("Thêm nhầm lớp", e.DeleteReason);
        Assert.DoesNotContain(learner, LearnerTable(await (await As(TestData.Gv01)).GetHtmlAsync($"/Instructor/Classes/Details/{classId}")));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_004_RemovalLogged()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        await RemoveAsync(await As(TestData.Admin), "Admin", classId, enrollment, "Lý do ghi log");
        var log = await Db(db => db.AuditLogs.AsNoTracking().Where(l => l.Action == "Enrollment removed" && l.Target!.Contains(learner)).FirstOrDefaultAsync());
        Assert.NotNull(log);
        Assert.Equal(TestData.Id(TestData.Admin), log!.UserId);
        Assert.Equal("Lý do ghi log", log.Details);
        Assert.True(log.CreatedAt > DateTime.UtcNow.AddMinutes(-5));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_DEL_005_RemoveWithoutReason()
    {
        var (classId, _, enrollment) = await ClassWithLearnerAsync();
        var admin = await As(TestData.Admin);
        await RemoveAsync(admin, "Admin", classId, enrollment, "");
        await RemoveAsync(admin, "Admin", classId, enrollment, "   ");
        Assert.False((await EnrollmentAsync(enrollment)).IsDeleted);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_006_InstructorCannotRemoveDirectly()
    {
        var (classId, _, enrollment) = await ClassWithLearnerAsync();
        var gv = await As(TestData.Gv01);
        var page = AppClient.Parse(await gv.GetHtmlAsync($"/Instructor/Classes/Details/{classId}"));
        Assert.Null(page.QuerySelector("form[action*='RemoveLearner']"));
        var r = await RemoveAsync(gv, "Instructor", classId, enrollment, "Xoá trực tiếp");
        Assert.True(r.IsBlocked() || (int)r.StatusCode == 405, $"{(int)r.StatusCode}");
        Assert.False((await EnrollmentAsync(enrollment)).IsDeleted);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_007_InstructorRequestsRemoval()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        AssertRedirect(await RequestAsync(await As(TestData.Gv01), classId, enrollment, "Thêm nhầm lớp"));
        Assert.True(await Db(db => db.EnrollmentRemovalRequests.AnyAsync(r => r.EnrollmentId == enrollment && r.Status == RequestStatus.Pending)));
        Assert.Contains(learner, Text(await (await As(TestData.Admin)).GetHtmlAsync("/Admin/RemovalRequests")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_DEL_008_RequestWithoutReason()
    {
        var (classId, _, enrollment) = await ClassWithLearnerAsync();
        await RequestAsync(await As(TestData.Gv01), classId, enrollment, "");
        Assert.False(await Db(db => db.EnrollmentRemovalRequests.AnyAsync(r => r.EnrollmentId == enrollment)));
    }

    private async Task<(int ClassId, string Learner, int Enrollment, int RequestId)> PendingRequestAsync()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        await RequestAsync(await As(TestData.Gv01), classId, enrollment, "Thêm nhầm lớp");
        var id = await Db(db => db.EnrollmentRemovalRequests.Where(r => r.EnrollmentId == enrollment).Select(r => r.RequestId).FirstAsync());
        return (classId, learner, enrollment, id);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_009_AdminApproves()
    {
        var (classId, learner, enrollment, request) = await PendingRequestAsync();
        AssertRedirect(await (await As(TestData.Admin)).PostFormAsync($"/Admin/RemovalRequests/Review/{request}", new { approve = true, note = "Đồng ý" },
            tokenFrom: "/Admin/RemovalRequests"));
        Assert.True((await EnrollmentAsync(enrollment)).IsDeleted);
        Assert.Equal(RequestStatus.Approved, await Db(db => db.EnrollmentRemovalRequests.Where(r => r.RequestId == request).Select(r => r.Status).FirstAsync()));
        Assert.DoesNotContain(learner, LearnerTable(await (await As(TestData.Gv01)).GetHtmlAsync($"/Instructor/Classes/Details/{classId}")));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_010_AdminRejects()
    {
        var (classId, learner, enrollment, request) = await PendingRequestAsync();
        AssertRedirect(await (await As(TestData.Admin)).PostFormAsync($"/Admin/RemovalRequests/Review/{request}", new { approve = false, note = "Không đủ căn cứ" },
            tokenFrom: "/Admin/RemovalRequests"));
        Assert.False((await EnrollmentAsync(enrollment)).IsDeleted);
        Assert.Equal(RequestStatus.Rejected, await Db(db => db.EnrollmentRemovalRequests.Where(r => r.RequestId == request).Select(r => r.Status).FirstAsync()));
        var gvPage = LearnerTable(await (await As(TestData.Gv01)).GetHtmlAsync($"/Instructor/Classes/Details/{classId}"));
        Assert.Contains(learner, gvPage);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_011_RequestInOtherClass()
    {
        var hv03Enrollment = await Db(db => db.ClassEnrollments.Where(e => e.ClassId == TestData.L02 && e.LearnerId == TestData.Id(TestData.Hv03))
            .Select(e => e.EnrollmentId).FirstAsync());
        await RequestAsync(await As(TestData.Gv01), TestData.L02, hv03Enrollment, "Đề xuất trái phép");
        Assert.False(await Db(db => db.EnrollmentRemovalRequests.AnyAsync(r => r.EnrollmentId == hv03Enrollment)));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_DEL_012_DuplicateRequest()
    {
        var (classId, _, enrollment, _) = await PendingRequestAsync();
        await RequestAsync(await As(TestData.Gv01), classId, enrollment, "Đề xuất lần hai");
        Assert.Equal(1, await Db(db => db.EnrollmentRemovalRequests.CountAsync(r => r.EnrollmentId == enrollment && r.Status == RequestStatus.Pending)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_DEL_013_RemovedLearnerLosesAccess()
    {
        var (classId, learner, enrollment) = await ClassWithLearnerAsync();
        var exercise = await Practical.CreateAsync(App, await As(TestData.Gv01), Unique("DEL013 "));
        await Practical.AssignAsync(App, classId, exercise, TestData.Gv01, mode: SolutionOpenMode.Immediately);
        var exam = await Db(async db =>
        {
            var e = new Exam
            {
                Title = Unique("DEL013 Đề "), DurationMinutes = 10, QuestionCount = 2, PassScore = 50, Status = ExamStatus.Published, IsPublished = true,
                CreatedById = TestData.Id(TestData.Gv01), SelectionMode = ExamSelectionMode.Random
            };
            e.Rules.Add(new ExamTopicRule { TopicId = TestData.CD01, QuestionCount = 2 });
            e.Classes.Add(new ExamClass { ClassId = classId, AssignedById = TestData.Id(TestData.Admin) });
            db.Exams.Add(e);
            await db.SaveChangesAsync();
            return e.ExamId;
        });
        await RemoveAsync(await As(TestData.Admin), "Admin", classId, enrollment, "Thêm nhầm lớp");
        var hv = await As(learner); // logs in again
        AssertBlocked(await hv.GetAsync($"/MyClasses/Details/{classId}"));
        var details = await hv.GetAsync($"/PracticalTask/Details/{exercise}");
        Assert.True(details.IsBlocked() || (int)details.StatusCode is >= 300 and < 400, $"{(int)details.StatusCode}");
        Assert.DoesNotContain("DEL013 Đề", Text(await hv.GetHtmlAsync("/Examination")));
        await hv.PostFormAsync($"/Examination/Start/{exam}", tokenFrom: "/Examination/History");
        var id = await UserIdAsync(learner);
        Assert.False(await Db(db => db.ExamAttempts.AnyAsync(a => a.ExamId == exam && a.LearnerId == id)));
    }
}
