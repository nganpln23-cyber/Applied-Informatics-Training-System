using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Starts the application once for all tests and seeds the data of TEST_CASES.md section 3.</summary>
public class AppFixture : IAsyncLifetime
{
    public TestAppFactory Factory { get; } = new();

    public AppClient Anonymous() => new(Factory.CreateClient());

    public async Task<AppClient> LoginAsync(string user, string? password = null)
    {
        var c = Anonymous();
        var r = await c.LoginAsync(user, password ?? TestData.Password);
        if (c.UserName is null) throw new InvalidOperationException($"Login {user} failed: {(int)r.StatusCode} {r.Location()}");
        return c;
    }

    /// <summary>Runs code with a fresh DI scope (DbContext, services) of the running app.</summary>
    public async Task<T> WithScopeAsync<T>(Func<IServiceProvider, Task<T>> work)
    {
        using var scope = Factory.Services.CreateScope();
        return await work(scope.ServiceProvider);
    }

    public Task WithScopeAsync(Func<IServiceProvider, Task> work) =>
        WithScopeAsync<int>(async sp => { await work(sp); return 0; });

    public Task<T> DbAsync<T>(Func<ApplicationDbContext, Task<T>> work) =>
        WithScopeAsync(sp => work(sp.GetRequiredService<ApplicationDbContext>()));

    private HashSet<string> _filesBefore = [];
    private string[] _storageRoots = [];

    /// <summary>Files under wwwroot/uploads and App_Data that existed before the run (new ones are removed at the end).</summary>
    private static HashSet<string> Snapshot(IEnumerable<string> roots) =>
        roots.Where(Directory.Exists).SelectMany(r => Directory.EnumerateFiles(r, "*", SearchOption.AllDirectories)).ToHashSet();

    public async Task InitializeAsync()
    {
        var web = WebProjectDir();
        _storageRoots = [Path.Combine(web, "wwwroot", "uploads"), Path.Combine(web, "App_Data")];
        _filesBefore = Snapshot(_storageRoots);
        _ = Factory.Server; // starts the app: migrations + roles + admin01 + demo data
        Factory.AssertTestDatabase();
        await WithScopeAsync(SeedAsync);
    }

    public static string WebProjectDir()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var p = Path.Combine(d.FullName, "AppliedInformaticsTraining.Web");
            if (File.Exists(Path.Combine(p, "AppliedInformaticsTraining.Web.csproj"))) return p;
        }
        throw new InvalidOperationException("Web project folder not found");
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        foreach (var f in Snapshot(_storageRoots).Except(_filesBefore))
            try { File.Delete(f); } catch (IOException) { }
        return Task.CompletedTask;
    }

    private static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var classes = sp.GetRequiredService<IClassService>();

        async Task<string> User(string name, string role)
        {
            var u = new ApplicationUser { UserName = name, Email = $"{name}@test.local", FullName = "Người dùng " + name, EmailConfirmed = true };
            var r = await users.CreateAsync(u, TestData.Password);
            if (!r.Succeeded) throw new InvalidOperationException(string.Join("; ", r.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(u, role);
            return u.Id;
        }

        TestData.UserIds[TestData.Admin] = (await users.FindByNameAsync(TestData.Admin))!.Id;
        foreach (var gv in new[] { TestData.Gv01, TestData.Gv02, TestData.Gv03 }) TestData.UserIds[gv] = await User(gv, AppRoles.Instructor);
        foreach (var hv in new[] { TestData.Hv01, TestData.Hv02, TestData.Hv03, TestData.Hv04, TestData.Hv05 })
            TestData.UserIds[hv] = await User(hv, AppRoles.Learner);
        var admin = TestData.Id(TestData.Admin);

        // Modules and topics
        var mh01 = new Module { Name = "Tin học văn phòng", Description = "MH01" };
        mh01.Topics.Add(new Topic { Name = "Word", DisplayOrder = 1 });
        mh01.Topics.Add(new Topic { Name = "PowerPoint", DisplayOrder = 2 });
        mh01.Topics.Add(new Topic { Name = "Excel", DisplayOrder = 3 });
        var mh02 = new Module { Name = "Tin học nâng cao MH02", Description = "MH02" };
        db.Modules.AddRange(mh01, mh02);
        await db.SaveChangesAsync();
        TestData.MH01 = mh01.ModuleId; TestData.MH02 = mh02.ModuleId;
        var topics = mh01.Topics.OrderBy(t => t.DisplayOrder).ToList();
        TestData.CD01 = topics[0].TopicId; TestData.CD02 = topics[1].TopicId; TestData.CD03 = topics[2].TopicId;

        // Classes: L01 (gv01) and L02 (gv03) running, L03 finished
        async Task<int> Class(string code, string instructor, int startOffset, int endOffset)
        {
            var form = new ClassFormViewModel
            {
                Code = code, Name = "Lớp " + code, ModuleId = TestData.MH01, InstructorId = TestData.Id(instructor),
                StartDate = DateTime.Today.AddDays(startOffset), EndDate = DateTime.Today.AddDays(endOffset), SessionCount = 15,
                StudyDays = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]
            };
            var (r, id) = await classes.CreateAsync(form, admin);
            if (!r.Succeeded) throw new InvalidOperationException(code + ": " + r.Errors[0].Message);
            return id;
        }
        TestData.L01 = await Class("L01", TestData.Gv01, -14, 60);
        TestData.L02 = await Class("L02", TestData.Gv03, -14, 60);
        TestData.L03 = await Class("L03", TestData.Gv01, -90, -2);
        Ensure(await classes.EnrollAsync(TestData.L01, "hv01,hv02", admin, true));
        Ensure(await classes.EnrollAsync(TestData.L02, "hv03", admin, true));
        // L03 is already locked (finished): the enrollment is added directly, as it was made while the class was running.
        db.ClassEnrollments.Add(new ClassEnrollment { ClassId = TestData.L03, LearnerId = TestData.Id(TestData.Hv05), EnrolledById = admin });
        await db.SaveChangesAsync();

        // Question bank: per topic 15 published (5 easy, 5 medium, 5 hard; 12 single + 3 multiple; images on some) + 1 draft
        var gv01 = TestData.Id(TestData.Gv01);
        var images = new[] { "/images/lessons/word-format.png", "/images/lessons/excel-sum.png" };
        var imageCount = 0;
        foreach (var (topicId, label) in new[] { (TestData.CD01, "Word"), (TestData.CD02, "PowerPoint"), (TestData.CD03, "Excel") })
        {
            for (var i = 1; i <= 15; i++)
            {
                var multi = i > 12;
                var q = new Question
                {
                    TopicId = topicId, Content = $"[{label}] Câu hỏi kiểm thử số {i}?", Explanation = $"Giải thích câu {label} {i}.",
                    Difficulty = (QuestionDifficulty)((i - 1) % 3 + 1), QuestionType = multi ? QuestionType.MultipleChoice : QuestionType.SingleChoice,
                    IsPublished = true, CreatedById = gv01,
                    ImagePath = i <= 2 && imageCount < 6 ? images[imageCount++ % 2] : null
                };
                // Options A..D; correct: A (single) or A and C (multiple)
                for (var o = 0; o < 4; o++)
                    q.AnswerOptions.Add(new AnswerOption { Content = $"Phương án {(char)('A' + o)}", DisplayOrder = o + 1, IsCorrect = o == 0 || (multi && o == 2) });
                db.Questions.Add(q);
            }
            var draft = new Question
            {
                TopicId = topicId, Content = $"[{label}] Câu hỏi NHÁP chưa công bố", Difficulty = QuestionDifficulty.Easy,
                QuestionType = QuestionType.SingleChoice, IsPublished = false, CreatedById = gv01
            };
            draft.AnswerOptions.Add(new AnswerOption { Content = "Đúng", IsCorrect = true, DisplayOrder = 1 });
            draft.AnswerOptions.Add(new AnswerOption { Content = "Sai", DisplayOrder = 2 });
            db.Questions.Add(draft);
        }
        var byGv03 = new Question
        {
            TopicId = TestData.CD01, Content = "[Word] Câu hỏi của gv03", Difficulty = QuestionDifficulty.Easy, QuestionType = QuestionType.SingleChoice,
            IsPublished = true, CreatedById = TestData.Id(TestData.Gv03)
        };
        byGv03.AnswerOptions.Add(new AnswerOption { Content = "Một", IsCorrect = true, DisplayOrder = 1 });
        byGv03.AnswerOptions.Add(new AnswerOption { Content = "Hai", DisplayOrder = 2 });
        db.Questions.Add(byGv03);
        await db.SaveChangesAsync();
        TestData.QuestionOfGv03 = byGv03.QuestionId;
        TestData.Unpublished = await db.Questions.Where(q => !q.IsPublished && q.Topic!.ModuleId == TestData.MH01).Select(q => q.QuestionId).ToListAsync();
        var multiQ = await db.Questions.Include(q => q.AnswerOptions)
            .FirstAsync(q => q.TopicId == TestData.CD01 && q.QuestionType == QuestionType.MultipleChoice);
        TestData.MultiQuestion = multiQ.QuestionId;
        TestData.MultiQuestionOptions = multiQ.AnswerOptions.OrderBy(o => o.DisplayOrder).Select(o => o.OptionId).ToArray();

        // Exam E01: 10 questions, 15 minutes, matrix over CD01-CD03, published for L01
        var e01 = new Exam
        {
            Title = "E01 Kiểm tra tin học văn phòng", DurationMinutes = 15, QuestionCount = 10, PassScore = 50, CreatedById = gv01,
            Status = ExamStatus.Published, IsPublished = true, PublishedById = admin, PublishedAt = DateTime.UtcNow,
            ReviewedById = admin, ReviewedAt = DateTime.UtcNow, SubmittedAt = DateTime.UtcNow
        };
        e01.Rules.Add(new ExamTopicRule { TopicId = TestData.CD01, QuestionCount = 4 });
        e01.Rules.Add(new ExamTopicRule { TopicId = TestData.CD02, QuestionCount = 3 });
        e01.Rules.Add(new ExamTopicRule { TopicId = TestData.CD03, QuestionCount = 3 });
        e01.Classes.Add(new ExamClass { ClassId = TestData.L01, AssignedById = admin });
        db.Exams.Add(e01);
        await db.SaveChangesAsync();
        TestData.E01 = e01.ExamId;

        // Practical exercises with checklists (total = max score 10) and practice sets assigned to L01 / L02
        PracticalExercise Pe(string title, int topic, OfficeApp app, string author) => new()
        {
            Title = title, Description = "Hướng dẫn: " + title, TopicId = topic, OfficeApp = app, MaxScore = 10, CreatedById = author,
            SolutionNote = "Bài giải tham khảo của " + title,
            Checklists =
            {
                new GradingChecklist { Criterion = "Tiêu chí 1", Points = 2, OrderIndex = 1 },
                new GradingChecklist { Criterion = "Tiêu chí 2", Points = 8, OrderIndex = 2 }
            }
        };
        var gv03 = TestData.Id(TestData.Gv03);
        var word = Pe("PE Word L01", TestData.CD01, OfficeApp.Word, gv01);
        var ppt = Pe("PE PowerPoint L01", TestData.CD02, OfficeApp.PowerPoint, gv01);
        var excel = Pe("PE Excel L01", TestData.CD03, OfficeApp.Excel, gv01);
        var l02 = Pe("PE Word L02", TestData.CD01, OfficeApp.Word, gv03);
        var unassigned = Pe("PE Word chưa giao", TestData.CD01, OfficeApp.Word, gv01);
        db.PracticalExercises.AddRange(word, ppt, excel, l02, unassigned);
        await db.SaveChangesAsync();
        TestData.PeWord = word.Id; TestData.PePpt = ppt.Id; TestData.PeExcel = excel.Id; TestData.PeL02 = l02.Id; TestData.PeUnassigned = unassigned.Id;

        var setL01 = new PracticeSet { Title = "Đề luyện tập L01", CreatedById = gv01 };
        setL01.Items.Add(new PracticeSetItem { PracticalExerciseId = word.Id, DisplayOrder = 1 });
        setL01.Items.Add(new PracticeSetItem { PracticalExerciseId = ppt.Id, DisplayOrder = 2 });
        setL01.Items.Add(new PracticeSetItem { PracticalExerciseId = excel.Id, DisplayOrder = 3 });
        var a1 = new PracticeAssignment
        {
            ClassId = TestData.L01, OpenAt = DateTime.Now.AddDays(-1), DueAt = DateTime.Now.AddDays(7),
            SolutionMode = SolutionOpenMode.AfterDue, AssignedById = gv01
        };
        setL01.Assignments.Add(a1);
        var setL02 = new PracticeSet { Title = "Đề luyện tập L02", CreatedById = gv03 };
        setL02.Items.Add(new PracticeSetItem { PracticalExerciseId = l02.Id, DisplayOrder = 1 });
        var a2 = new PracticeAssignment
        {
            ClassId = TestData.L02, OpenAt = DateTime.Now.AddDays(-1), DueAt = DateTime.Now.AddDays(7),
            SolutionMode = SolutionOpenMode.Immediately, AssignedById = gv03
        };
        setL02.Assignments.Add(a2);
        db.PracticeSets.AddRange(setL01, setL02);
        await db.SaveChangesAsync();
        TestData.SetL01 = setL01.Id; TestData.SetL02 = setL02.Id; TestData.AssignL01 = a1.Id; TestData.AssignL02 = a2.Id;
    }

    private static void Ensure(OperationResult r)
    {
        if (!r.Succeeded) throw new InvalidOperationException(r.Errors[0].Message);
    }
}

[CollectionDefinition(Name)]
public class AppCollection : ICollectionFixture<AppFixture>
{
    public const string Name = "App";
}
