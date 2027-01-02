using System.Net;
using System.Text.Json;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M06 - Ngân hàng câu hỏi (Instructor/Questions, Admin/QuestionBank, QuestionImageService).</summary>
[Trait("Module", "M06")]
public class M06_QuestionBankTests(AppFixture app) : TestBase(app)
{
    /// <summary>Fields of QuestionFormVm. <paramref name="options"/>: (content, isCorrect).</summary>
    public static List<(string, object)> QuestionFields(int topicId, string content, string type, string difficulty,
        (string Content, bool Correct)[] options, bool publish = true, string? explanation = "Giải thích chi tiết")
    {
        var f = new List<(string, object)>
        {
            ("TopicId", topicId), ("Content", content), ("Difficulty", difficulty), ("QuestionType", type),
            ("IsPublished", publish ? "true" : "false")
        };
        if (explanation is not null) f.Add(("Explanation", explanation));
        for (var i = 0; i < options.Length; i++)
        {
            f.Add(($"Options[{i}].Content", options[i].Content));
            f.Add(($"Options[{i}].DisplayOrder", i + 1));
            if (options[i].Correct) f.Add(($"Options[{i}].IsCorrect", "true"));
        }
        return f;
    }

    public static (string, bool)[] Four(params int[] correct) =>
        Enumerable.Range(0, 4).Select(i => ($"Phương án {(char)('A' + i)}", correct.Contains(i))).ToArray();

    private static Task<HttpResponseMessage> CreateAsync(AppClient c, List<(string, object)> fields) =>
        c.PostMultipartAsync("/Instructor/Questions/Create", TestFiles.Form([.. fields]), "/Instructor/Questions/Create");

    private Task<int> CountAsync(string content) => Db(db => db.Questions.CountAsync(q => q.Content == content));

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_001_CreateSingleChoice()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB001 Câu một đáp án ");
        AssertRedirect(await CreateAsync(c, QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four(1))));
        var q = await Db(db => db.Questions.Include(x => x.AnswerOptions).FirstAsync(x => x.Content == content));
        Assert.Equal(4, q.AnswerOptions.Count);
        Assert.Single(q.AnswerOptions, o => o.IsCorrect);
        Assert.Equal("Giải thích chi tiết", q.Explanation);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_018_AdminCreatesQuestion()
    {
        var c = await As(TestData.Admin);
        Assert.Contains("/Admin/QuestionBank/Create", await c.GetHtmlAsync("/Admin/QuestionBank"));
        var content = Unique("QB018 Admin tạo câu hỏi ");
        Task<HttpResponseMessage> Post(params int[] correct) => c.PostMultipartAsync("/Admin/QuestionBank/Create",
            TestFiles.Form([.. QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four(correct))]), "/Admin/QuestionBank/Create");
        await AssertFormRejectedAsync(await Post());
        AssertRedirect(await Post(2));
        Assert.Equal(TestData.Id(TestData.Admin), await Db(db => db.Questions.Where(q => q.Content == content).Select(q => q.CreatedById).SingleAsync()));
        AssertBlocked(await (await As(TestData.Gv01)).GetAsync("/Admin/QuestionBank/Create"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_002_SingleChoiceWithoutCorrectRejected()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB002 Không có đáp án đúng ");
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four())));
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four(), publish: false)));
        Assert.Equal(0, await CountAsync(content));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_003_SingleChoiceWithTwoCorrectRejected()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB003 Hai đáp án đúng ");
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four(0, 1))));
        Assert.Equal(0, await CountAsync(content));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_004_CreateMultipleChoice()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB004 Câu nhiều đáp án ");
        AssertRedirect(await CreateAsync(c, QuestionFields(TestData.CD01, content, "MultipleChoice", "Medium", Four(0, 2))));
        var q = await Db(db => db.Questions.Include(x => x.AnswerOptions).FirstAsync(x => x.Content == content));
        Assert.Equal(2, q.AnswerOptions.Count(o => o.IsCorrect));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_005_MultipleChoiceWithOneCorrectRejected()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB005 Nhiều đáp án một đúng ");
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, content, "MultipleChoice", "Medium", Four(0))));
        Assert.Equal(0, await CountAsync(content));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_006_EmptyOrDuplicateOptionsRejected()
    {
        var c = await As(TestData.Gv01);
        var empty = Unique("QB006a Phương án rỗng ");
        AssertNotAccepted(await CreateAsync(c, QuestionFields(TestData.CD01, empty, "SingleChoice", "Easy",
            [("A", true), ("", false), ("C", false), ("D", false)])));
        Assert.Equal(0, await CountAsync(empty));
        var dup = Unique("QB006b Phương án trùng ");
        AssertNotAccepted(await CreateAsync(c, QuestionFields(TestData.CD01, dup, "SingleChoice", "Easy",
            [("Giống nhau", true), ("Giống nhau", false), ("C", false), ("D", false)])));
        Assert.Equal(0, await CountAsync(dup));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_007_ContentLength()
    {
        var c = await As(TestData.Gv01);
        var ok = Unique("QB007") + new string('x', 2000);
        ok = ok[..2000];
        AssertRedirect(await CreateAsync(c, QuestionFields(TestData.CD01, ok, "SingleChoice", "Easy", Four(0))));
        var tooLong = Unique("QB007") + new string('y', 2001);
        tooLong = tooLong[..2001];
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, tooLong, "SingleChoice", "Easy", Four(0))));
        Assert.Equal(0, await CountAsync(tooLong));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_008_UnknownDifficultyRejected()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB008 Độ khó lạ ");
        await AssertFormRejectedAsync(await CreateAsync(c, QuestionFields(TestData.CD01, content, "SingleChoice", "VeryHard", Four(0))));
        Assert.Equal(0, await CountAsync(content));
    }

    private async Task<(int QuestionId, string Path)> CreateWithImageAsync(AppClient c, int topicId, string content)
    {
        var fields = QuestionFields(topicId, content, "SingleChoice", "Easy", Four(0));
        fields.Add(("ImageFile", ("ok.png", TestFiles.Png())));
        AssertRedirect(await CreateAsync(c, fields));
        return await Db(db => db.Questions.Where(q => q.Content == content).Select(q => new ValueTuple<int, string>(q.QuestionId, q.ImagePath!)).FirstAsync());
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_009_QuestionImageShownEverywhere()
    {
        // own topic + class so the practice page and the exam contain only this question
        var topicId = await Db(async db =>
        {
            var t = new Topic { ModuleId = TestData.MH01, Name = Unique("Chủ đề ảnh "), DisplayOrder = 50 };
            db.Topics.Add(t);
            await db.SaveChangesAsync();
            return t.TopicId;
        });
        var gv = await As(TestData.Gv01);
        var (qid, path) = await CreateWithImageAsync(gv, topicId, Unique("QB009 Câu có hình "));
        Assert.StartsWith("/uploads/questions/", path);
        // 1) the stored image is served
        await AssertOkAsync(await gv.GetAsync(path));
        // 2) preview (edit page of the author)
        Assert.Contains(path, await gv.GetHtmlAsync($"/Instructor/Questions/Edit/{qid}"));
        // 3) in an exam opened by a learner, and in practice
        var learner = await NewUserAsync();
        var classId = await NewClassAsync(TestData.Gv01, false, learner);
        var examId = await Db(async db =>
        {
            var e = new Exam
            {
                Title = Unique("Đề có hình "), DurationMinutes = 10, QuestionCount = 1, PassScore = 50, CreatedById = TestData.Id(TestData.Gv01),
                Status = ExamStatus.Published, IsPublished = true
            };
            e.Rules.Add(new ExamTopicRule { TopicId = topicId, QuestionCount = 1 });
            e.Classes.Add(new ExamClass { ClassId = classId, AssignedById = TestData.Id(TestData.Admin) });
            db.Exams.Add(e);
            await db.SaveChangesAsync();
            return e.ExamId;
        });
        var hv = await As(learner);
        var attempt = await ExamHelpers.StartAsync(hv, examId);
        Assert.Contains(path, await hv.GetHtmlAsync($"/Examination/Take/{attempt}"));
        Assert.Contains(path, await hv.GetHtmlAsync($"/Practice?topicId={topicId}"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_010_FakeImageRejectedByContent()
    {
        var c = await As(TestData.Gv01);
        var content = Unique("QB010 Ảnh giả ");
        var fields = QuestionFields(TestData.CD01, content, "SingleChoice", "Easy", Four(0));
        fields.Add(("ImageFile", ("fake.png", TestFiles.Exe())));
        await AssertFormRejectedAsync(await CreateAsync(c, fields));
        Assert.Equal(0, await CountAsync(content));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_011_ImageSizeLimit()
    {
        var c = await As(TestData.Gv01);
        var okContent = Unique("QB011 Ảnh 2MB ");
        var ok = QuestionFields(TestData.CD01, okContent, "SingleChoice", "Easy", Four(0));
        ok.Add(("ImageFile", ("ok.png", TestFiles.PngOfSize(2 * 1024 * 1024))));
        AssertRedirect(await CreateAsync(c, ok));
        var bigContent = Unique("QB011 Ảnh quá lớn ");
        var big = QuestionFields(TestData.CD01, bigContent, "SingleChoice", "Easy", Four(0));
        big.Add(("ImageFile", ("big.png", TestFiles.PngOfSize(2 * 1024 * 1024 + 1))));
        await AssertFormRejectedAsync(await CreateAsync(c, big), "2 MB");
        Assert.Equal(0, await CountAsync(bigContent));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_012_ImageStoredSafely()
    {
        var c = await As(TestData.Gv01);
        var (_, path) = await CreateWithImageAsync(c, TestData.CD01, Unique("QB012 Lưu ảnh "));
        Assert.Matches("^/uploads/questions/[0-9a-f]{32}\\.png$", path);
        Assert.DoesNotContain("ok", Path.GetFileNameWithoutExtension(path));
        Assert.False(Path.IsPathRooted(path.TrimStart('/')));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_013_SearchFilterSortPage()
    {
        var c = await As(TestData.Gv01);
        var search = Text(await c.GetHtmlAsync("/Instructor/Questions?SearchText=" + Uri.EscapeDataString("[Excel] Câu hỏi kiểm thử số 7")));
        Assert.Contains("[Excel] Câu hỏi kiểm thử số 7", search);
        Assert.DoesNotContain("[Word] Câu hỏi kiểm thử số 7", search);
        var filtered = Text(await c.GetHtmlAsync($"/Instructor/Questions?TopicId={TestData.CD02}&Difficulty=Hard&QuestionType=MultipleChoice&IsPublished=true&PageSize=50"));
        Assert.Contains("[PowerPoint] Câu hỏi kiểm thử số 15", filtered); // #15 = Hard + multiple choice
        Assert.DoesNotContain("[PowerPoint] Câu hỏi kiểm thử số 1?", filtered);
        Assert.DoesNotContain("[Word]", filtered);
        // filter by author: done on the Admin bank (an instructor list holds only the instructor's own questions)
        var byAuthor = Text(await (await As(TestData.Admin)).GetHtmlAsync($"/Admin/QuestionBank?CreatedById={TestData.Id(TestData.Gv03)}&PageSize=50"));
        Assert.Contains("Câu hỏi của gv03", byAuthor);
        Assert.DoesNotContain("Câu hỏi kiểm thử số", byAuthor);
        var p1 = Text(await c.GetHtmlAsync($"/Instructor/Questions?TopicId={TestData.CD03}&SortBy=oldest&Page=1"));
        var p2 = Text(await c.GetHtmlAsync($"/Instructor/Questions?TopicId={TestData.CD03}&SortBy=oldest&Page=2"));
        Assert.Contains("[Excel] Câu hỏi kiểm thử số 1?", p1);
        Assert.DoesNotContain("[Excel] Câu hỏi kiểm thử số 1?", p2);
        var newest = Text(await c.GetHtmlAsync($"/Instructor/Questions?TopicId={TestData.CD03}&SortBy=newest&Page=1"));
        Assert.NotEqual(p1, newest);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_014_InstructorEditsOnlyOwnQuestions()
    {
        var c = await As(TestData.Gv01);
        var id = TestData.QuestionOfGv03;
        var before = await Db(db => db.Questions.AsNoTracking().FirstAsync(q => q.QuestionId == id));
        var edit = await c.GetAsync($"/Instructor/Questions/Edit/{id}");
        Assert.True(edit.IsBlocked() || (int)edit.StatusCode is >= 300 and < 400, $"edit page opened: {(int)edit.StatusCode}");
        var fields = QuestionFields(TestData.CD01, "Đã bị gv01 sửa", "SingleChoice", "Easy", Four(0));
        fields.Add(("QuestionId", id));
        await c.PostMultipartAsync($"/Instructor/Questions/Edit/{id}", TestFiles.Form([.. fields]), "/Instructor/Questions/Create");
        await c.PostFormAsync($"/Instructor/Questions/Delete/{id}", tokenFrom: "/Instructor/Questions/Create");
        await c.PostFormAsync($"/Instructor/Questions/TogglePublish/{id}", tokenFrom: "/Instructor/Questions/Create");
        var after = await Db(db => db.Questions.AsNoTracking().FirstOrDefaultAsync(q => q.QuestionId == id));
        Assert.NotNull(after);
        Assert.Equal(before.Content, after!.Content);
        Assert.Equal(before.IsPublished, after.IsPublished);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_QB_015_AdminManagesEveryQuestion()
    {
        var c = await As(TestData.Admin);
        var q = await Db(db => db.Questions.AsNoTracking().FirstAsync(x => x.CreatedById == TestData.Id(TestData.Gv01) && x.TopicId == TestData.CD02));
        Assert.Contains(q.Content, Text(await c.GetHtmlAsync("/Admin/QuestionBank?SearchText=" + Uri.EscapeDataString(q.Content))));
        // edit a question created by gv01
        var edit = await c.GetAsync($"/Admin/QuestionBank/Edit/{q.QuestionId}");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_016_UnpublishedQuestionsNeverUsed()
    {
        var unpublishedContents = await Db(db => db.Questions.Where(q => TestData.Unpublished.Contains(q.QuestionId)).Select(q => q.Content).ToListAsync());
        Assert.Equal(3, unpublishedContents.Count);
        var hv = await As(TestData.Hv01);
        foreach (var topic in new[] { TestData.CD01, TestData.CD02, TestData.CD03 })
        {
            var html = await hv.GetHtmlAsync($"/Practice?topicId={topic}&count=50");
            Assert.DoesNotContain("NHÁP", html);
        }
        // exam generation from the matrix: 30 generations of E01
        await App.WithScopeAsync(async sp =>
        {
            var gen = sp.GetRequiredService<IExamGenerationService>();
            var db = sp.GetRequiredService<AppliedInformaticsTraining.Web.Data.ApplicationDbContext>();
            var exam = await db.Exams.Include(e => e.Rules).FirstAsync(e => e.ExamId == TestData.E01);
            for (var i = 0; i < 30; i++)
            {
                var (result, questions) = await gen.GenerateAsync(exam);
                Assert.True(result.Succeeded);
                Assert.DoesNotContain(questions, q => TestData.Unpublished.Contains(q.QuestionId));
            }
        });
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_QB_017_LearnerCannotReadQuestionBank()
    {
        var hv = await As(TestData.Hv01);
        AssertBlocked(await hv.GetAsync("/Instructor/Questions"));
        AssertBlocked(await hv.GetAsync("/Admin/QuestionBank"));
        foreach (var url in new[] { $"/Practice?topicId={TestData.CD01}&count=50", "/Practice?mode=review", "/Progress/AdaptiveSet?count=20" })
        {
            var r = await hv.GetAsync(url);
            var body = await r.BodyAsync();
            Assert.DoesNotContain("IsCorrect", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("data-correct", body, StringComparison.OrdinalIgnoreCase);
        }
    }
}

/// <summary>M07 - Luyện tập trắc nghiệm (Practice/Index, Practice/Check).</summary>
[Trait("Module", "M07")]
public class M07_PracticeTests(AppFixture app) : TestBase(app)
{
    public static async Task<JsonElement> CheckAsync(AppClient c, int questionId, int[] options, int topicId = 0)
    {
        var r = await c.PostJsonAsync("/Practice/Check", new { questionId, selectedOptionIds = options, seconds = 12 },
            tokenFrom: $"/Practice?topicId={(topicId == 0 ? TestData.CD01 : topicId)}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return JsonDocument.Parse(await r.BodyAsync()).RootElement;
    }

    private static Task<List<(int Id, int[] Correct, int[] Wrong, QuestionType Type)>> KeyAsync(AppFixture app, int topicId) =>
        app.DbAsync(async db => (await db.Questions.Where(q => q.TopicId == topicId && q.IsPublished).Include(q => q.AnswerOptions).ToListAsync())
            .Select(q => (q.QuestionId, q.AnswerOptions.Where(o => o.IsCorrect).Select(o => o.OptionId).ToArray(),
                q.AnswerOptions.Where(o => !o.IsCorrect).Select(o => o.OptionId).ToArray(), q.QuestionType)).ToList());

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PRC_001_OnlyPublishedQuestionsOfTopic()
    {
        var hv = await As(TestData.Hv01);
        var doc = AppClient.Parse(await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD02}&count=50"));
        var ids = doc.QuerySelectorAll("[data-question-id]").Select(e => int.Parse(e.GetAttribute("data-question-id")!)).ToList();
        Assert.NotEmpty(ids);
        var allowed = await Db(db => db.Questions.Where(q => q.TopicId == TestData.CD02 && q.IsPublished).Select(q => q.QuestionId).ToListAsync());
        Assert.All(ids, id => Assert.Contains(id, allowed));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PRC_002_NoAnswerOrExplanationBeforeSubmit()
    {
        var hv = await As(TestData.Hv01);
        var html = await hv.GetHtmlAsync($"/Practice?topicId={TestData.CD01}&count=50");
        Assert.DoesNotContain("IsCorrect", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Giải thích câu Word", html);
        Assert.DoesNotContain("Giải thích chi tiết", html);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PRC_003_SingleChoiceFeedback()
    {
        var hv = await As(await NewLearnerInL01Async());
        var single = (await KeyAsync(App, TestData.CD01)).Where(q => q.Type == QuestionType.SingleChoice && q.Wrong.Length > 0).Take(2).ToList();
        var right = await CheckAsync(hv, single[0].Id, single[0].Correct);
        Assert.True(right.GetProperty("ok").GetBoolean());
        Assert.True(right.GetProperty("isCorrect").GetBoolean());
        Assert.False(string.IsNullOrEmpty(right.GetProperty("explanation").GetString()));
        var wrong = await CheckAsync(hv, single[1].Id, [single[1].Wrong[0]]);
        Assert.False(wrong.GetProperty("isCorrect").GetBoolean());
        Assert.False(string.IsNullOrEmpty(wrong.GetProperty("explanation").GetString()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_PRC_004_MultipleChoiceExactMatch()
    {
        var hv = await As(await NewLearnerInL01Async());
        var o = TestData.MultiQuestionOptions; // A, B, C, D - correct A and C
        var ac = await CheckAsync(hv, TestData.MultiQuestion, [o[0], o[2]]);
        var a = await CheckAsync(hv, TestData.MultiQuestion, [o[0]]);
        var abc = await CheckAsync(hv, TestData.MultiQuestion, [o[0], o[1], o[2]]);
        Assert.True(ac.GetProperty("isCorrect").GetBoolean());
        Assert.False(a.GetProperty("isCorrect").GetBoolean());
        Assert.False(abc.GetProperty("isCorrect").GetBoolean());
        foreach (var r in new[] { ac, a, abc }) Assert.False(string.IsNullOrEmpty(r.GetProperty("explanation").GetString()));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_PRC_005_SubmitWithoutSelection()
    {
        var learner = await NewLearnerInL01Async();
        var hv = await As(learner);
        var id = (await KeyAsync(App, TestData.CD01))[0].Id;
        var r = await CheckAsync(hv, id, []);
        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.Contains("chọn", r.GetProperty("message").GetString());
        var learnerId = await UserIdAsync(learner);
        Assert.Equal(0, await Db(db => db.LearningActivities.CountAsync(x => x.LearnerId == learnerId)));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_PRC_006_EmptyTopicFriendly()
    {
        var topicId = await Db(async db =>
        {
            var t = new Topic { ModuleId = TestData.MH01, Name = Unique("Chủ đề rỗng "), DisplayOrder = 60 };
            db.Topics.Add(t);
            await db.SaveChangesAsync();
            return t.TopicId;
        });
        var hv = await As(TestData.Hv01);
        var r = await hv.GetAsync($"/Practice?topicId={topicId}");
        await AssertOkAsync(r);
        Assert.Contains("empty-state", await r.BodyAsync());
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_PRC_007_ResultsStoredForProgress()
    {
        var learner = await NewLearnerInL01Async();
        var hv = await As(learner);
        var key = (await KeyAsync(App, TestData.CD03)).Where(q => q.Type == QuestionType.SingleChoice).Take(5).ToList();
        for (var i = 0; i < 5; i++) await CheckAsync(hv, key[i].Id, i < 3 ? key[i].Correct : [key[i].Wrong[0]], TestData.CD03);
        var learnerId = await UserIdAsync(learner);
        var acts = await Db(db => db.LearningActivities.Where(a => a.LearnerId == learnerId && a.TopicId == TestData.CD03).ToListAsync());
        Assert.Equal(5, acts.Count);
        Assert.Equal(3, acts.Count(a => a.IsCorrect == true));
    }

    private async Task<string> NewLearnerInL01Async()
    {
        var learner = await NewUserAsync();
        await EnrollDirectAsync(TestData.L01, learner);
        return learner;
    }
}
