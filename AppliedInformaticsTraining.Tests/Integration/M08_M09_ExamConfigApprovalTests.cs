using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>Exam form helpers (ExamManagementControllerBase: Create / Edit / Submit / Approve / Reject / Publish).</summary>
public static class ExamForms
{
    public record Rule(int TopicId, int Count, string? Difficulty = null);

    public static List<KeyValuePair<string, string?>> Fields(string title, int duration, IEnumerable<Rule> rules, decimal passScore = 50,
        bool submit = false)
    {
        var f = new List<KeyValuePair<string, string?>>
        {
            new("Title", title), new("DurationMinutes", duration.ToString()), new("PassScore", passScore.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("SelectionMode", "Random"), new("ShuffleQuestions", "true"), new("ShuffleOptions", "true"), new("ShowAnswersAfterSubmit", "true"),
            new("SubmitForReview", submit ? "true" : "false")
        };
        var i = 0;
        foreach (var r in rules)
        {
            f.Add(new($"Rules[{i}].TopicId", r.TopicId.ToString()));
            f.Add(new($"Rules[{i}].QuestionCount", r.Count.ToString()));
            if (r.Difficulty is not null) f.Add(new($"Rules[{i}].Difficulty", r.Difficulty));
            i++;
        }
        return f;
    }

    public static Rule[] Standard => [new(TestData.CD01, 4), new(TestData.CD02, 4), new(TestData.CD03, 4)];

    /// <summary>Creates an exam through the form as <paramref name="c"/> (Instructor or Admin area) and returns its id.</summary>
    public static async Task<int> CreateAsync(AppFixture app, AppClient c, string area, string title, Rule[]? rules = null, bool submit = false,
        int duration = 30)
    {
        var r = await c.PostFormAsync($"/{area}/Exams/Create", Fields(title, duration, rules ?? Standard, submit: submit), tokenFrom: $"/{area}/Exams/Create");
        if ((int)r.StatusCode is < 300 or >= 400) throw new InvalidOperationException($"Exam not created: {(int)r.StatusCode}");
        return await app.DbAsync(db => db.Exams.Where(e => e.Title == title).Select(e => e.ExamId).FirstAsync());
    }

    public static Task<ExamStatus> StatusAsync(AppFixture app, int examId) =>
        app.DbAsync(db => db.Exams.Where(e => e.ExamId == examId).Select(e => e.Status).FirstAsync());

    public static Task<HttpResponseMessage> PostAsync(AppClient c, string area, string action, int examId, object? form = null) =>
        c.PostFormAsync($"/{area}/Exams/{action}/{examId}", form, tokenFrom: $"/{area}/Exams/Details/{examId}");

    /// <summary>Draft -> PendingReview (author) -> Approved (admin).</summary>
    public static async Task<int> ApprovedExamAsync(AppFixture app, AppClient author, AppClient admin, string title)
    {
        var id = await CreateAsync(app, author, "Instructor", title, submit: true);
        await PostAsync(admin, "Admin", "Approve", id, new { note = "OK" });
        return id;
    }
}

/// <summary>M08 - Cấu hình và tạo đề (Exams/Create, PracticeSets, Admin/Exams/Assign, Publish).</summary>
[Trait("Module", "M08")]
public class M08_ExamConfigTests(AppFixture app) : TestBase(app)
{
    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_001_CreateExamDraft()
    {
        var c = await As(TestData.Gv01);
        var title = Unique("EXCFG001 Đề 12 câu ");
        var r = await c.PostFormAsync("/Instructor/Exams/Create", ExamForms.Fields(title, 30, ExamForms.Standard, 50), tokenFrom: "/Instructor/Exams/Create");
        AssertRedirect(r, "/Instructor/Exams/Details/");
        var exam = await Db(db => db.Exams.Include(e => e.Rules).FirstAsync(e => e.Title == title));
        Assert.Equal(ExamStatus.Draft, exam.Status);
        Assert.Equal(12, exam.Rules.Sum(x => x.QuestionCount));
        Assert.Equal(30, exam.DurationMinutes);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXCFG_002_DurationBounds()
    {
        var c = await As(TestData.Gv01);
        foreach (var (minutes, ok) in new[] { (0, false), (1, true), (240, true), (241, false) })
        {
            var title = Unique($"EXCFG002 {minutes} phút ");
            var r = await c.PostFormAsync("/Instructor/Exams/Create", ExamForms.Fields(title, minutes, ExamForms.Standard), tokenFrom: "/Instructor/Exams/Create");
            if (ok) AssertRedirect(r); else await AssertFormRejectedAsync(r);
            Assert.Equal(ok, await Db(db => db.Exams.AnyAsync(e => e.Title == title)));
        }
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXCFG_003_QuestionCountBounds()
    {
        // Enough published questions for 200: a dedicated topic with 201 questions.
        var topicId = await Db(async db =>
        {
            var t = new Topic { ModuleId = TestData.MH01, Name = Unique("Chủ đề 201 câu "), DisplayOrder = 70 };
            db.Topics.Add(t);
            await db.SaveChangesAsync();
            for (var i = 0; i < 201; i++)
            {
                var q = new Question
                {
                    TopicId = t.TopicId, Content = $"Câu số lượng {i}", Difficulty = QuestionDifficulty.Easy, QuestionType = QuestionType.SingleChoice,
                    IsPublished = true, CreatedById = TestData.Id(TestData.Gv01)
                };
                q.AnswerOptions.Add(new AnswerOption { Content = "Đ", IsCorrect = true, DisplayOrder = 1 });
                q.AnswerOptions.Add(new AnswerOption { Content = "S", DisplayOrder = 2 });
                db.Questions.Add(q);
            }
            await db.SaveChangesAsync();
            return t.TopicId;
        });
        var c = await As(TestData.Gv01);
        foreach (var (count, ok) in new[] { (0, false), (1, true), (200, true), (201, false) })
        {
            var title = Unique($"EXCFG003 {count} câu ");
            var r = await c.PostFormAsync("/Instructor/Exams/Create", ExamForms.Fields(title, 30, [new ExamForms.Rule(topicId, count)]),
                tokenFrom: "/Instructor/Exams/Create");
            if (ok) AssertRedirect(r); else await AssertFormRejectedAsync(r);
            Assert.Equal(ok, await Db(db => db.Exams.AnyAsync(e => e.Title == title)));
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_004_MatrixLimitedByAvailableQuestions()
    {
        // CD02 has exactly 5 published Hard questions (#3, #6, #9, #12, #15)
        Assert.Equal(5, await Db(db => db.Questions.CountAsync(q => q.TopicId == TestData.CD02 && q.IsPublished && q.Difficulty == QuestionDifficulty.Hard)));
        var c = await As(TestData.Gv01);
        var six = Unique("EXCFG004 6 câu khó ");
        var r6 = await c.PostFormAsync("/Instructor/Exams/Create",
            ExamForms.Fields(six, 30, [new ExamForms.Rule(TestData.CD02, 6, "Hard")], submit: true), tokenFrom: "/Instructor/Exams/Create");
        // Blocked = the form comes back with the error, or the draft is kept but cannot be sent for review; the message names the cell.
        var page = (int)r6.StatusCode is >= 300 and < 400 ? await c.FollowAsync(r6) : await r6.BodyAsync();
        var message = (int)r6.StatusCode is >= 300 and < 400 ? ClientFlowExtensions.Flash(page) : Text(page);
        Assert.True(HasValidationError(page) || FlashExtensions.HasFlashError(page), "no error message");
        Assert.Contains("PowerPoint", message);
        Assert.False(await Db(db => db.Exams.AnyAsync(e => e.Title == six && e.Status != ExamStatus.Draft)));
        var five = Unique("EXCFG004 5 câu khó ");
        AssertRedirect(await c.PostFormAsync("/Instructor/Exams/Create",
            ExamForms.Fields(five, 30, [new ExamForms.Rule(TestData.CD02, 5, "Hard")], submit: true), tokenFrom: "/Instructor/Exams/Create"));
        Assert.Equal(ExamStatus.PendingReview, await Db(db => db.Exams.Where(e => e.Title == five).Select(e => e.Status).FirstAsync()));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXCFG_005_MatrixTotalMustEqualQuestionCount()
    {
        // The form has no separate "question count" field: the count of the exam is the sum of the matrix.
        var c = await As(TestData.Gv01);
        var title = Unique("EXCFG005 ");
        var fields = ExamForms.Fields(title, 30, [new ExamForms.Rule(TestData.CD01, 5), new ExamForms.Rule(TestData.CD02, 5)]);
        fields.Add(new("QuestionCount", "12"));
        var r = await c.PostFormAsync("/Instructor/Exams/Create", fields, tokenFrom: "/Instructor/Exams/Create");
        await AssertFormRejectedAsync(r);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXCFG_006_ManualSelection()
    {
        var ids = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD01 && q.IsPublished).OrderBy(q => q.QuestionId).Take(10)
            .Select(q => q.QuestionId).ToListAsync());
        var c = await As(TestData.Gv01);
        var title = Unique("EXCFG006 chọn tay ");
        var f = new List<KeyValuePair<string, string?>>
        {
            new("Title", title), new("DurationMinutes", "20"), new("PassScore", "50"), new("SelectionMode", "Manual"),
            new("ShuffleQuestions", "true"), new("ShuffleOptions", "true")
        };
        f.AddRange(ids.Select(id => new KeyValuePair<string, string?>("QuestionIds", id.ToString())));
        AssertRedirect(await c.PostFormAsync("/Instructor/Exams/Create", f, tokenFrom: "/Instructor/Exams/Create"));
        var stored = await Db(db => db.Exams.Where(e => e.Title == title).SelectMany(e => e.Questions.Select(q => q.QuestionId)).ToListAsync());
        Assert.Equal(ids.OrderBy(x => x), stored.OrderBy(x => x));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_EXCFG_007_ExamOnlyTakesQuizQuestions()
    {
        var c = await As(TestData.Gv01);
        var title = Unique("EXCFG007 ");
        var f = new List<KeyValuePair<string, string?>>
        {
            new("Title", title), new("DurationMinutes", "20"), new("PassScore", "50"), new("SelectionMode", "Manual"),
            // id of a practical exercise posted as a question id, plus fields a practical exercise would need
            new("QuestionIds", "999999"), new("PracticalExerciseIds", TestData.PeWord.ToString())
        };
        await AssertFormRejectedAsync(await c.PostFormAsync("/Instructor/Exams/Create", f, tokenFrom: "/Instructor/Exams/Create"));
        Assert.False(await Db(db => db.Exams.AnyAsync(e => e.Title == title)));
        // the exam form offers no practical exercise
        Assert.DoesNotContain("PE Word L01", await c.GetHtmlAsync("/Instructor/Exams/Create"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_008_PracticeSetWithWordPowerPointExcel()
    {
        var c = await As(TestData.Gv01);
        var title = Unique("EXCFG008 Đề luyện 3 phần ");
        var f = new List<KeyValuePair<string, string?>> { new("Title", title), new("Description", "Word + PowerPoint + Excel") };
        foreach (var id in new[] { TestData.PeWord, TestData.PePpt, TestData.PeExcel }) f.Add(new("ExerciseIds", id.ToString()));
        AssertRedirect(await c.PostFormAsync("/Instructor/PracticeSets/Create", f, tokenFrom: "/Instructor/PracticeSets/Create"));
        var apps = await Db(db => db.PracticeSets.Where(s => s.Title == title).SelectMany(s => s.Items.Select(i => i.PracticalExercise!.OfficeApp)).ToListAsync());
        Assert.Equal(3, apps.Count);
        Assert.Equal(new HashSet<OfficeApp> { OfficeApp.Word, OfficeApp.PowerPoint, OfficeApp.Excel }, apps.ToHashSet());
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_009_AdminUploadsExamFile()
    {
        var c = await As(TestData.Admin);
        var title = Unique("EXCFG009 Đề upload ");
        var form = TestFiles.Form(("Title", title), ("DurationMinutes", 20), ("PassScore", 50), ("SelectionMode", "Random"),
            ("Rules[0].TopicId", TestData.CD01), ("Rules[0].QuestionCount", 3), ("Attachment", ("de-thi.docx", TestFiles.Docx())));
        AssertRedirect(await c.PostMultipartAsync("/Admin/Exams/Create", form, "/Admin/Exams/Create"));
        var id = await Db(db => db.Exams.Where(e => e.Title == title).Select(e => e.ExamId).FirstAsync());
        var file = await c.GetAsync($"/Admin/Exams/Attachment/{id}");
        await AssertOkAsync(file);
        Assert.Equal(TestFiles.Docx().Length, (await file.Content.ReadAsByteArrayAsync()).Length);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_010_InstructorAssignsOnlyOwnClass()
    {
        var gv = await As(TestData.Gv01);
        var admin = await As(TestData.Admin);
        var id = await ExamForms.ApprovedExamAsync(App, gv, admin, Unique("EXCFG010 "));
        Assert.Equal(ExamStatus.Approved, await ExamForms.StatusAsync(App, id));
        // 1) gv01 assigns the approved exam to L01 (Publish action of the instructor area)
        var own = await gv.PostFormAsync($"/Instructor/Exams/Publish/{id}", new { classIds = TestData.L01 }, tokenFrom: $"/Instructor/Exams/Details/{id}");
        Assert.True(await Db(db => db.ExamClasses.AnyAsync(x => x.ExamId == id && x.ClassId == TestData.L01)),
            $"gv01 could not assign the exam to L01 ({(int)own.StatusCode} {own.Location()})");
        // 2) gv01 assigns it to L02
        await gv.PostFormAsync($"/Instructor/Exams/Publish/{id}", new { classIds = TestData.L02 }, tokenFrom: $"/Instructor/Exams/Details/{id}");
        Assert.False(await Db(db => db.ExamClasses.AnyAsync(x => x.ExamId == id && x.ClassId == TestData.L02)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_EXCFG_011_LearnersSeeOnlyPublishedExamsOfTheirClass()
    {
        var gv = await As(TestData.Gv01);
        var draft = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("EXCFG011 Nháp "));
        var pending = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("EXCFG011 Chờ duyệt "), submit: true);
        // classes assigned directly although not published (worst case)
        await Db(async db =>
        {
            foreach (var id in new[] { draft, pending })
                db.ExamClasses.Add(new ExamClass { ExamId = id, ClassId = TestData.L01, AssignedById = TestData.Id(TestData.Admin) });
            return await db.SaveChangesAsync();
        });
        var hv01 = Text(await (await As(TestData.Hv01)).GetHtmlAsync("/Examination"));
        Assert.Contains("E01 Kiểm tra tin học văn phòng", hv01);
        Assert.DoesNotContain("EXCFG011", hv01);
        var hv03 = Text(await (await As(TestData.Hv03)).GetHtmlAsync("/Examination"));
        Assert.DoesNotContain("E01 Kiểm tra tin học văn phòng", hv03);
        Assert.DoesNotContain("EXCFG011", hv03);
    }
}

/// <summary>M09 - Quy trình duyệt đề (Submit / AssignReviewer / Approve / Reject / Publish).</summary>
[Trait("Module", "M09")]
public class M09_ApprovalTests(AppFixture app) : TestBase(app)
{
    private Task<List<ExamReviewHistory>> HistoryAsync(int id) =>
        Db(db => db.ExamReviewHistory.AsNoTracking().Where(h => h.ExamId == id).OrderBy(h => h.Id).ToListAsync());

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_001_AdminAssignsInstructorToUpload()
    {
        var admin = await As(TestData.Admin);
        var title = Unique("APV001 Đề được giao ");
        AssertRedirect(await admin.PostFormAsync("/Admin/Exams/Assign", new
        {
            Title = title, AssignedToId = TestData.Id(TestData.Gv01), DueDate = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"), Note = "Đề cho L01"
        }, tokenFrom: "/Admin/Exams/Assign"));
        var id = await Db(db => db.Exams.Where(e => e.Title == title).Select(e => e.ExamId).FirstAsync());
        var gv = await As(TestData.Gv01);
        Assert.Contains(title, Text(await gv.GetHtmlAsync("/Instructor/Exams")));
        // gv01 fills it in (upload the exam content) and submits it
        var form = TestFiles.Form(("Title", title), ("DurationMinutes", 20), ("PassScore", 50), ("SelectionMode", "Random"),
            ("Rules[0].TopicId", TestData.CD01), ("Rules[0].QuestionCount", 5), ("Attachment", ("de.docx", TestFiles.Docx())),
            ("SubmitForReview", "true"));
        AssertRedirect(await gv.PostMultipartAsync($"/Instructor/Exams/Edit/{id}", form, $"/Instructor/Exams/Edit/{id}"));
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_002_InstructorProposesExam()
    {
        var gv = await As(TestData.Gv01);
        var title = Unique("APV002 Đề tự đề xuất ");
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", title, submit: true);
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
        Assert.Contains(title, Text(await (await As(TestData.Admin)).GetHtmlAsync("/Admin/Exams/Reviews")));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_003_AdminApproves()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV003 "), submit: true);
        AssertRedirect(await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "Approve", id, new { note = "Đạt" }));
        var e = await Db(db => db.Exams.AsNoTracking().FirstAsync(x => x.ExamId == id));
        Assert.Equal(ExamStatus.Approved, e.Status);
        Assert.Equal(TestData.Id(TestData.Admin), e.ReviewedById);
        Assert.NotNull(e.ReviewedAt);
        Assert.Contains(await HistoryAsync(id), h => h.Action == ExamReviewAction.Approved && h.ActorId == TestData.Id(TestData.Admin));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_004_AdminRejectsWithReason()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV004 "), submit: true);
        AssertRedirect(await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "Reject", id, new { reason = "Câu 3 sai đáp án" }));
        Assert.Equal(ExamStatus.Rejected, await ExamForms.StatusAsync(App, id));
        Assert.Contains("Câu 3 sai đáp án", Text(await gv.GetHtmlAsync($"/Instructor/Exams/Details/{id}")));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_005_RejectWithoutReasonBlocked()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV005 "), submit: true);
        var admin = await As(TestData.Admin);
        await ExamForms.PostAsync(admin, "Admin", "Reject", id, new { reason = "" });
        await ExamForms.PostAsync(admin, "Admin", "Reject", id, new { reason = "     " });
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_006_ResubmitAfterRejection()
    {
        var gv = await As(TestData.Gv01);
        var title = Unique("APV006 ");
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", title, submit: true);
        await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "Reject", id, new { reason = "Thiếu câu Excel khó" });
        AssertRedirect(await gv.PostFormAsync($"/Instructor/Exams/Edit/{id}", ExamForms.Fields(title + " (sửa)", 30, ExamForms.Standard, submit: true),
            tokenFrom: $"/Instructor/Exams/Edit/{id}"));
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
        Assert.Contains(await HistoryAsync(id), h => h.Action == ExamReviewAction.Rejected && h.Note == "Thiếu câu Excel khó");
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_007_AssignedReviewerCanApprove()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV007 "), submit: true);
        AssertRedirect(await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "AssignReviewer", id, new { reviewerId = TestData.Id(TestData.Gv02) }));
        var gv02 = await As(TestData.Gv02);
        Assert.Contains("APV007", Text(await gv02.GetHtmlAsync("/Instructor/Exams/Reviews")));
        AssertRedirect(await ExamForms.PostAsync(gv02, "Instructor", "Approve", id, new { note = "OK" }));
        Assert.Equal(ExamStatus.Approved, await ExamForms.StatusAsync(App, id));
        Assert.Contains(await HistoryAsync(id), h => h.Action == ExamReviewAction.Approved && h.ActorId == TestData.Id(TestData.Gv02));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_008_UnassignedInstructorCannotReview()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV008 "), submit: true);
        await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "AssignReviewer", id, new { reviewerId = TestData.Id(TestData.Gv02) });
        var gv03 = await As(TestData.Gv03);
        await gv03.PostFormAsync($"/Instructor/Exams/Approve/{id}", new { note = "x" }, tokenFrom: "/Instructor/Exams");
        await gv03.PostFormAsync($"/Instructor/Exams/Reject/{id}", new { reason = "không đạt yêu cầu" }, tokenFrom: "/Instructor/Exams");
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_009_NoSelfReview()
    {
        var gv = await As(TestData.Gv01);
        var id = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV009 "), submit: true);
        var admin = await As(TestData.Admin);
        var r = await ExamForms.PostAsync(admin, "Admin", "AssignReviewer", id, new { reviewerId = TestData.Id(TestData.Gv01) });
        Assert.True(FlashExtensions.HasFlashError(await admin.FollowAsync(r)));
        Assert.Null(await Db(db => db.Exams.Where(e => e.ExamId == id).Select(e => e.ReviewerId).FirstAsync()));
        await ExamForms.PostAsync(gv, "Instructor", "Approve", id, new { note = "tự duyệt" });
        Assert.Equal(ExamStatus.PendingReview, await ExamForms.StatusAsync(App, id));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_010_PublishOnlyApproved()
    {
        var gv = await As(TestData.Gv01);
        var admin = await As(TestData.Admin);
        var draft = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV010 Nháp "));
        var pending = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV010 Chờ "), submit: true);
        var rejected = await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV010 Từ chối "), submit: true);
        await ExamForms.PostAsync(admin, "Admin", "Reject", rejected, new { reason = "Không đạt" });
        foreach (var id in new[] { draft, pending, rejected })
        {
            await ExamForms.PostAsync(admin, "Admin", "Publish", id, new { classIds = TestData.L01 });
            Assert.False(await Db(db => db.Exams.Where(e => e.ExamId == id).Select(e => e.IsPublished).FirstAsync()));
        }
        var approved = await ExamForms.ApprovedExamAsync(App, gv, admin, Unique("APV010 Đã duyệt "));
        AssertRedirect(await ExamForms.PostAsync(admin, "Admin", "Publish", approved, new { classIds = TestData.L01 }));
        Assert.Equal(ExamStatus.Published, await ExamForms.StatusAsync(App, approved));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_APV_011_CannotApproveDraft()
    {
        var id = await ExamForms.CreateAsync(App, await As(TestData.Gv01), "Instructor", Unique("APV011 "));
        await ExamForms.PostAsync(await As(TestData.Admin), "Admin", "Approve", id, new { note = "x" });
        Assert.Equal(ExamStatus.Draft, await ExamForms.StatusAsync(App, id));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_APV_012_ConcurrentReviewersOnlyOneWins()
    {
        var id = await ExamForms.CreateAsync(App, await As(TestData.Gv01), "Instructor", Unique("APV012 "), submit: true);
        var admin = await As(TestData.Admin);
        await ExamForms.PostAsync(admin, "Admin", "AssignReviewer", id, new { reviewerId = TestData.Id(TestData.Gv02) });
        var gv02 = await As(TestData.Gv02);
        var adminToken = await admin.TokenAsync($"/Admin/Exams/Details/{id}");
        var gvToken = await gv02.TokenAsync($"/Instructor/Exams/Details/{id}");
        HttpRequestMessage Req(string url, string token, params (string, string)[] f) => new(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent([.. f.Select(x => new KeyValuePair<string, string>(x.Item1, x.Item2)),
                new("__RequestVerificationToken", token)])
        };
        for (var round = 0; round < 1; round++)
        {
            var reject = admin.Http.SendAsync(Req($"/Admin/Exams/Reject/{id}", adminToken, ("reason", "Từ chối song song")));
            var approve = gv02.Http.SendAsync(Req($"/Instructor/Exams/Approve/{id}", gvToken, ("note", "Duyệt song song")));
            await Task.WhenAll(reject, approve);
        }
        var history = (await HistoryAsync(id)).Where(h => h.Action is ExamReviewAction.Approved or ExamReviewAction.Rejected).ToList();
        var status = await ExamForms.StatusAsync(App, id);
        Assert.Single(history);
        Assert.Equal(history[0].Action == ExamReviewAction.Approved ? ExamStatus.Approved : ExamStatus.Rejected, status);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_013_FullReviewHistory()
    {
        var admin = await As(TestData.Admin);
        var title = Unique("APV013 ");
        await admin.PostFormAsync("/Admin/Exams/Assign", new { Title = title, AssignedToId = TestData.Id(TestData.Gv01), Note = "Soạn đề" },
            tokenFrom: "/Admin/Exams/Assign");
        var id = await Db(db => db.Exams.Where(e => e.Title == title).Select(e => e.ExamId).FirstAsync());
        var gv = await As(TestData.Gv01);
        await gv.PostFormAsync($"/Instructor/Exams/Edit/{id}", ExamForms.Fields(title, 30, ExamForms.Standard, submit: true), tokenFrom: $"/Instructor/Exams/Edit/{id}");
        await ExamForms.PostAsync(admin, "Admin", "Reject", id, new { reason = "Sửa lại câu 2" });
        await gv.PostFormAsync($"/Instructor/Exams/Edit/{id}", ExamForms.Fields(title, 30, ExamForms.Standard, submit: true), tokenFrom: $"/Instructor/Exams/Edit/{id}");
        await ExamForms.PostAsync(admin, "Admin", "AssignReviewer", id, new { reviewerId = TestData.Id(TestData.Gv02) });
        await ExamForms.PostAsync(await As(TestData.Gv02), "Instructor", "Approve", id, new { note = "OK" });
        var h = await HistoryAsync(id);
        Assert.Contains(h, x => x.TargetUserId == TestData.Id(TestData.Gv01));                          // assigned author
        Assert.Contains(h, x => x.Action == ExamReviewAction.Rejected && x.Note == "Sửa lại câu 2");
        Assert.Contains(h, x => x.Action == ExamReviewAction.ReviewerAssigned && x.TargetUserId == TestData.Id(TestData.Gv02));
        Assert.Contains(h, x => x.Action == ExamReviewAction.Approved && x.ActorId == TestData.Id(TestData.Gv02));
        Assert.All(h, x => Assert.True(x.At > DateTime.UtcNow.AddHours(-1)));
        var page = Text(await admin.GetHtmlAsync($"/Admin/Exams/Details/{id}"));
        Assert.Contains("Sửa lại câu 2", page);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_APV_014_PublishApprovedToClass()
    {
        var gv = await As(TestData.Gv01);
        var admin = await As(TestData.Admin);
        var title = Unique("APV014 Phát hành ");
        var id = await ExamForms.ApprovedExamAsync(App, gv, admin, title);
        AssertRedirect(await ExamForms.PostAsync(admin, "Admin", "Publish", id, new { classIds = TestData.L01 }));
        Assert.Contains(title, Text(await (await As(TestData.Hv01)).GetHtmlAsync("/Examination")));
        Assert.DoesNotContain(title, Text(await (await As(TestData.Hv03)).GetHtmlAsync("/Examination")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_APV_015_EditApprovedExam()
    {
        var gv = await As(TestData.Gv01);
        var title = Unique("APV015 ");
        var id = await ExamForms.ApprovedExamAsync(App, gv, await As(TestData.Admin), title);
        await gv.PostFormAsync($"/Instructor/Exams/Edit/{id}", ExamForms.Fields(title + " đã sửa", 45, ExamForms.Standard),
            tokenFrom: $"/Instructor/Exams/Details/{id}");
        var e = await Db(db => db.Exams.AsNoTracking().FirstAsync(x => x.ExamId == id));
        // [Giả định] back to PendingReview, or editing refused
        Assert.True(e.Status == ExamStatus.PendingReview || (e.Status == ExamStatus.Approved && e.Title == title && e.DurationMinutes == 30),
            $"status {e.Status}, title '{e.Title}'");
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_APV_016_StatusBadges()
    {
        var gv = await As(TestData.Gv01);
        await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV016 Nháp "));
        await ExamForms.CreateAsync(App, gv, "Instructor", Unique("APV016 Chờ "), submit: true);
        var doc = AppClient.Parse(await (await As(TestData.Admin)).GetHtmlAsync("/Admin/Exams"));
        var badges = doc.QuerySelectorAll(".badge, .badge-soft").Select(b => (b.ClassName, b.TextContent.Trim())).Distinct().ToList();
        var labels = badges.Select(b => b.Item2).ToHashSet();
        Assert.Contains(labels, l => l.Contains("Nháp"));
        Assert.Contains(labels, l => l.Contains("Chờ duyệt"));
        Assert.Contains(labels, l => l.Contains("phát hành", StringComparison.OrdinalIgnoreCase));
        var draftClass = badges.First(b => b.Item2.Contains("Nháp")).ClassName;
        var pendingClass = badges.First(b => b.Item2.Contains("Chờ duyệt")).ClassName;
        Assert.NotEqual(draftClass, pendingClass);
    }
}
