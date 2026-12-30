using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M03 - Quản lý người dùng (Admin/Users).</summary>
[Trait("Module", "M03")]
public class M03_UserTests(AppFixture app) : TestBase(app)
{
    private async Task<Dictionary<string, string?>> EditFormAsync(string userName)
    {
        var u = await Db(db => db.Users.FirstAsync(x => x.UserName == userName));
        var role = await App.WithScopeAsync(async sp => (await sp.GetRequiredService<UserManager<ApplicationUser>>().GetRolesAsync(u)).First());
        return new() { ["Id"] = u.Id, ["FullName"] = u.FullName, ["Email"] = u.Email, ["Role"] = role, ["IsActive"] = u.IsActive ? "true" : "false" };
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_USR_001_SearchFilterPaging()
    {
        var c = await As(TestData.Admin);
        var byName = Text(await c.GetHtmlAsync("/Admin/Users?Search=hv03"));
        Assert.Contains("hv03", byName);
        Assert.DoesNotContain("hv01", byName);
        var instructors = Text(await c.GetHtmlAsync("/Admin/Users?Role=Instructor"));
        Assert.Contains("gv01", instructors);
        Assert.DoesNotContain("hv01", instructors);
        var page1 = await c.GetHtmlAsync("/Admin/Users?Page=1");
        var page2 = await c.GetHtmlAsync("/Admin/Users?Page=2");
        Assert.Contains("pagination", page1);
        Assert.NotEqual(Text(page1), Text(page2));
        // inactive filter
        var off = await NewUserAsync();
        await Db(async db => { (await db.Users.FirstAsync(x => x.UserName == off)).IsActive = false; return await db.SaveChangesAsync(); });
        var inactive = Text(await c.GetHtmlAsync("/Admin/Users?Status=inactive"));
        Assert.Contains(off, inactive);
        Assert.DoesNotContain("hv01", inactive);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_USR_002_EditBasicInfo()
    {
        var hv = await NewUserAsync();
        var c = await As(TestData.Admin);
        var form = await EditFormAsync(hv);
        form["FullName"] = "Họ Tên Đã Sửa";
        AssertRedirect(await c.PostFormAsync("/Admin/Users/Edit", form));
        Assert.Equal("Họ Tên Đã Sửa", await Db(db => db.Users.Where(x => x.UserName == hv).Select(x => x.FullName).FirstAsync()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_USR_003_DeactivateBlocksNextRequestAndReactivate()
    {
        var hv = await NewUserAsync();
        var session = await As(hv);
        await AssertOkAsync(await session.GetAsync("/Progress"));
        var admin = await As(TestData.Admin);
        var id = await UserIdAsync(hv);
        AssertRedirect(await admin.PostFormAsync($"/Admin/Users/ToggleActive/{id}", new { active = "false" }));
        Assert.True((await session.GetAsync("/Progress")).IsRedirectTo("/Account/Login"), "next request of the deactivated user must be rejected");
        AssertRedirect(await admin.PostFormAsync($"/Admin/Users/ToggleActive/{id}", new { active = "true" }));
        var again = Anonymous();
        await again.LoginAsync(hv, TestData.Password);
        Assert.Equal(hv, again.UserName);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_USR_004_AssignInstructorRole()
    {
        var hv = await NewUserAsync();
        var admin = await As(TestData.Admin);
        var form = await EditFormAsync(hv);
        form["Role"] = AppRoles.Instructor;
        AssertRedirect(await admin.PostFormAsync("/Admin/Users/Edit", form));
        var c = await As(hv);
        await AssertOkAsync(await c.GetAsync("/Instructor/Dashboard"));
        AssertBlocked(await c.GetAsync("/Admin/Users"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_USR_005_LastActiveAdminIsProtected()
    {
        // admin01 is the only active Admin of the system
        Assert.Equal(1, await App.WithScopeAsync(async sp =>
            (await sp.GetRequiredService<UserManager<ApplicationUser>>().GetUsersInRoleAsync(AppRoles.Admin)).Count(u => u.IsActive)));
        var admin01Id = TestData.Id(TestData.Admin);
        // A second admin performs the attempts (an admin cannot deactivate himself anyway)
        var helper = await NewUserAsync(AppRoles.Instructor, "helper");
        var helperClient = await As(TestData.Admin);
        // 1) deactivate admin01 - run as admin01 itself (only admin available)
        var r1 = await helperClient.PostFormAsync($"/Admin/Users/ToggleActive/{admin01Id}", new { active = "false" });
        Assert.True(FlashExtensions.HasFlashError(await helperClient.FollowAsync(r1)));
        // 2) remove the Admin role of admin01
        var form = await EditFormAsync(TestData.Admin);
        form["Role"] = AppRoles.Instructor;
        var r2 = await helperClient.PostFormAsync("/Admin/Users/Edit", form);
        await AssertFormRejectedAsync(r2);
        Assert.True(await Db(db => db.Users.Where(u => u.Id == admin01Id).Select(u => u.IsActive).FirstAsync()));
        // 3) create admin02, then remove the Admin role of admin01 is allowed (restore afterwards)
        var admin02 = Unique("admin02_");
        AssertRedirect(await helperClient.PostFormAsync("/Admin/Users/Create", new
        {
            FullName = "Quản trị 02", UserName = admin02, Email = admin02 + "@test.local", Role = AppRoles.Admin, IsActive = "true",
            Password = TestData.Password, ConfirmPassword = TestData.Password
        }));
        var c2 = await As(admin02);
        var demote = await EditFormAsync(TestData.Admin);
        demote["Role"] = AppRoles.Instructor;
        AssertRedirect(await c2.PostFormAsync("/Admin/Users/Edit", demote));
        // restore admin01 and remove admin02 so other tests keep the documented data
        var restore = await EditFormAsync(TestData.Admin);
        restore["Role"] = AppRoles.Admin;
        AssertRedirect(await c2.PostFormAsync("/Admin/Users/Edit", restore));
        var demote02 = await EditFormAsync(admin02);
        demote02["IsActive"] = "false";
        AssertRedirect(await (await As(TestData.Admin)).PostFormAsync("/Admin/Users/Edit", demote02));
        _ = helper;
    }
}

/// <summary>M04 - Môn học và chủ đề (Admin/Modules, Admin/Topics).</summary>
[Trait("Module", "M04")]
public class M04_ModuleTopicTests(AppFixture app) : TestBase(app)
{
    private Task<HttpResponseMessage> CreateModule(AppClient c, string name) =>
        c.PostFormAsync("/Admin/Modules/Create", new { Name = name, Description = "Mô tả", IsActive = "true" });

    private Task<HttpResponseMessage> CreateTopic(AppClient c, int moduleId, string name, int order = 1) =>
        c.PostFormAsync("/Admin/Topics/Create", new { ModuleId = moduleId, Name = name, DisplayOrder = order, IsActive = "true" });

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SUB_001_CreateModule()
    {
        var c = await As(TestData.Admin);
        AssertRedirect(await CreateModule(c, "Tin học căn bản"));
        Assert.Contains("Tin học căn bản", Text(await c.GetHtmlAsync("/Admin/Modules?Search=căn bản")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_002_DuplicateModuleName()
    {
        var c = await As(TestData.Admin);
        await AssertFormRejectedAsync(await CreateModule(c, "Tin học văn phòng"));
        await Assert.ThrowsAsync<DbUpdateException>(() => Db(async db =>
        {
            db.Modules.Add(new Module { Name = "Tin học văn phòng" });
            return await db.SaveChangesAsync();
        }));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_003_NameLength()
    {
        var c = await As(TestData.Admin);
        await AssertFormRejectedAsync(await CreateModule(c, "A"));
        AssertRedirect(await CreateModule(c, "AB"));
        AssertRedirect(await CreateModule(c, new string('M', 100)));
        await AssertFormRejectedAsync(await CreateModule(c, new string('N', 101)));
        await AssertFormRejectedAsync(await CreateTopic(c, TestData.MH02, "T"));
        AssertRedirect(await CreateTopic(c, TestData.MH02, "TB"));
        AssertRedirect(await CreateTopic(c, TestData.MH02, new string('T', 100)));
        await AssertFormRejectedAsync(await CreateTopic(c, TestData.MH02, new string('U', 101)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SUB_004_ModuleHasManyTopicsInOrder()
    {
        var c = await As(TestData.Admin);
        var name = Unique("Module nhiều chủ đề ");
        AssertRedirect(await CreateModule(c, name));
        var id = await Db(db => db.Modules.Where(m => m.Name == name).Select(m => m.ModuleId).FirstAsync());
        AssertRedirect(await CreateTopic(c, id, "Chủ đề C", 3));
        AssertRedirect(await CreateTopic(c, id, "Chủ đề A", 1));
        AssertRedirect(await CreateTopic(c, id, "Chủ đề B", 2));
        await c.GetHtmlAsync($"/Admin/Modules/Details/{id}"); // consumes the flash message of the last create
        var html = Text(await c.GetHtmlAsync($"/Admin/Modules/Details/{id}"));
        var a = html.IndexOf("Chủ đề A", StringComparison.Ordinal);
        var b = html.IndexOf("Chủ đề B", StringComparison.Ordinal);
        var cc = html.IndexOf("Chủ đề C", StringComparison.Ordinal);
        Assert.True(a >= 0 && a < b && b < cc, "topics must be listed under the module in display order");
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_005_DuplicateTopicName()
    {
        var c = await As(TestData.Admin);
        await AssertFormRejectedAsync(await CreateTopic(c, TestData.MH01, "Word"));
        var name = Unique("Module có Word ");
        AssertRedirect(await CreateModule(c, name));
        var id = await Db(db => db.Modules.Where(m => m.Name == name).Select(m => m.ModuleId).FirstAsync());
        AssertRedirect(await CreateTopic(c, id, "Word"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_006_TopicNeedsModule()
    {
        var c = await As(TestData.Admin);
        var before = await Db(db => db.Topics.CountAsync());
        await AssertFormRejectedAsync(await c.PostFormAsync("/Admin/Topics/Create", new { Name = "Không có môn", DisplayOrder = 1, IsActive = "true" }));
        Assert.Equal(before, await Db(db => db.Topics.CountAsync()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SUB_007_TopicInUseCannotBeDeleted()
    {
        var c = await As(TestData.Admin);
        var questions = await Db(db => db.Questions.CountAsync(q => q.TopicId == TestData.CD01));
        var exercises = await Db(db => db.PracticalExercises.CountAsync(p => p.TopicId == TestData.CD01));
        var r = await c.PostFormAsync($"/Admin/Topics/Delete/{TestData.CD01}");
        Assert.True(await Db(db => db.Topics.AnyAsync(t => t.TopicId == TestData.CD01)), "CD01 was deleted");
        Assert.True(FlashExtensions.HasFlashError(await c.FollowAsync(r)) || HasValidationError(await r.BodyAsync()), "no message shown");
        Assert.Equal(questions, await Db(db => db.Questions.CountAsync(q => q.TopicId == TestData.CD01)));
        Assert.Equal(exercises, await Db(db => db.PracticalExercises.CountAsync(p => p.TopicId == TestData.CD01)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_008_ModuleInUseCannotBeDeleted()
    {
        var c = await As(TestData.Admin);
        await c.PostFormAsync($"/Admin/Modules/Delete/{TestData.MH01}");
        Assert.True(await Db(db => db.Modules.AnyAsync(m => m.ModuleId == TestData.MH01)));
        Assert.Equal(3, await Db(db => db.Topics.CountAsync(t => t.ModuleId == TestData.MH01 && (t.TopicId == TestData.CD01 || t.TopicId == TestData.CD02 || t.TopicId == TestData.CD03))));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_SUB_009_InactiveModuleHiddenFromLearners()
    {
        // A module with a topic and a published question, so it is visible to learners before being deactivated.
        var name = Unique("Môn ngưng hoạt động ");
        var moduleId = await Db(async db =>
        {
            var m = new Module { Name = name };
            var t = new Topic { Name = "Chủ đề ẩn", DisplayOrder = 1 };
            m.Topics.Add(t);
            db.Modules.Add(m);
            await db.SaveChangesAsync();
            var q = new Question
            {
                TopicId = t.TopicId, Content = "Câu của môn ẩn", Difficulty = QuestionDifficulty.Easy, QuestionType = QuestionType.SingleChoice,
                IsPublished = true, CreatedById = TestData.Id(TestData.Gv01)
            };
            q.AnswerOptions.Add(new AnswerOption { Content = "Đ", IsCorrect = true, DisplayOrder = 1 });
            q.AnswerOptions.Add(new AnswerOption { Content = "S", DisplayOrder = 2 });
            db.Questions.Add(q);
            await db.SaveChangesAsync();
            return m.ModuleId;
        });
        var learner = await NewUserAsync();
        await NewClassOnModuleAsync(moduleId, TestData.Gv01, false, learner);
        var hv = await As(learner);
        Assert.Contains(name, Text(await hv.GetHtmlAsync("/Practice")));
        var admin = await As(TestData.Admin);
        AssertRedirect(await admin.PostFormAsync($"/Admin/Modules/ToggleActive/{moduleId}", new { active = "false" }));
        Assert.DoesNotContain(name, Text(await hv.GetHtmlAsync("/Practice")));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_SUB_010_SearchModulesAndTopics()
    {
        var c = await As(TestData.Admin);
        var topics = Text(await c.GetHtmlAsync("/Admin/Topics?Search=Excel"));
        Assert.Contains("Excel", topics);
        Assert.DoesNotContain("PowerPoint", topics);
        var modules = Text(await c.GetHtmlAsync("/Admin/Modules?Search=văn phòng"));
        Assert.Contains("Tin học văn phòng", modules);
        Assert.DoesNotContain("MH02", modules);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_SUB_011_ModuleDetailsListsItsClasses()
    {
        var c = await As(TestData.Admin);
        var html = Text(await c.GetHtmlAsync($"/Admin/Modules/Details/{TestData.MH01}"));
        Assert.Contains("L01", html);
        Assert.Contains("L02", html);
        Assert.Contains("L03", html);
    }
}

/// <summary>M05 - Lớp học (Admin/Classes, Instructor/Classes, MyClasses).</summary>
[Trait("Module", "M05")]
public class M05_ClassTests(AppFixture app) : TestBase(app)
{
    private static List<KeyValuePair<string, string?>> ClassForm(string code, string? instructorId, DateTime start, DateTime end,
        int? classId = null)
    {
        var f = new List<KeyValuePair<string, string?>>
        {
            new("Code", code), new("Name", "Lớp " + code), new("ModuleId", TestData.MH01.ToString()),
            new("InstructorId", instructorId), new("StartDate", start.ToString("yyyy-MM-dd")), new("EndDate", end.ToString("yyyy-MM-dd")),
            new("SessionCount", "15"), new("StudyDays", "Monday"), new("StudyDays", "Wednesday"), new("StudyDays", "Friday"),
            new("StartTime", "07:30"), new("EndTime", "10:30"), new("Room", "P.101")
        };
        if (classId is not null) f.Add(new("ClassId", classId.ToString()));
        return f;
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_001_CreateClassWith15Sessions()
    {
        var c = await As(TestData.Admin);
        var code = Unique("NEW");
        AssertRedirect(await c.PostFormAsync("/Admin/Classes/Create",
            ClassForm(code, TestData.Id(TestData.Gv02), DateTime.Today, DateTime.Today.AddDays(70))));
        var cls = await Db(db => db.Classes.Include(x => x.Sessions).FirstAsync(x => x.Code == code));
        Assert.Equal(TestData.Id(TestData.Gv02), cls.InstructorId);
        Assert.Equal(15, cls.Sessions.Count);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_002_ClassWithoutInstructorRejected()
    {
        var c = await As(TestData.Admin);
        var code = Unique("NOGV");
        await AssertFormRejectedAsync(await c.PostFormAsync("/Admin/Classes/Create", ClassForm(code, "", DateTime.Today, DateTime.Today.AddDays(70))));
        Assert.False(await Db(db => db.Classes.AnyAsync(x => x.Code == code)));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_003_OneInstructorPerClass()
    {
        var classId = await NewClassAsync(TestData.Gv01);
        var cls = await Db(db => db.Classes.AsNoTracking().FirstAsync(x => x.ClassId == classId));
        var c = await As(TestData.Admin);
        // POST with two instructors: the class keeps a single InstructorId column
        var form = ClassForm(cls.Code, TestData.Id(TestData.Gv01), cls.StartDate, cls.EndDate, classId);
        form.Add(new("InstructorId", TestData.Id(TestData.Gv02)));
        await c.PostFormAsync($"/Admin/Classes/Edit/{classId}", form);
        Assert.Equal(TestData.Id(TestData.Gv01), await Db(db => db.Classes.Where(x => x.ClassId == classId).Select(x => x.InstructorId).FirstAsync()));
        // gv02 cannot be enrolled into the class either (not a learner)
        await c.PostFormAsync($"/Admin/Classes/Enroll/{classId}", new { userNames = TestData.Gv02 });
        Assert.False(await Db(db => db.ClassEnrollments.AnyAsync(e => e.ClassId == classId && e.LearnerId == TestData.Id(TestData.Gv02))));
        AssertBlocked(await (await As(TestData.Gv02)).GetAsync($"/Instructor/Classes/Details/{classId}"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_CLS_004_ChangeInstructor()
    {
        var classId = await NewClassAsync(TestData.Gv01);
        var cls = await Db(db => db.Classes.AsNoTracking().FirstAsync(x => x.ClassId == classId));
        var c = await As(TestData.Admin);
        AssertRedirect(await c.PostFormAsync($"/Admin/Classes/Edit/{classId}", ClassForm(cls.Code, TestData.Id(TestData.Gv02), cls.StartDate, cls.EndDate, classId)));
        AssertBlocked(await (await As(TestData.Gv01)).GetAsync($"/Instructor/Classes/Details/{classId}"));
        await AssertOkAsync(await (await As(TestData.Gv02)).GetAsync($"/Instructor/Classes/Details/{classId}"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_CLS_005_EndBeforeStartRejected()
    {
        var c = await As(TestData.Admin);
        var code = Unique("BAD");
        await AssertFormRejectedAsync(await c.PostFormAsync("/Admin/Classes/Create",
            ClassForm(code, TestData.Id(TestData.Gv02), DateTime.Today, DateTime.Today.AddDays(-1))));
        Assert.False(await Db(db => db.Classes.AnyAsync(x => x.Code == code)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_CLS_006_Timetable15SessionsWithinDates()
    {
        var cls = await Db(db => db.Classes.Include(x => x.Sessions).AsNoTracking().FirstAsync(x => x.ClassId == TestData.L01));
        Assert.Equal(15, cls.Sessions.Count);
        Assert.All(cls.Sessions, s => Assert.InRange(s.Date.Date, cls.StartDate.Date, cls.EndDate.Date));
        var html = await (await As(TestData.Admin)).GetHtmlAsync($"/Admin/Classes/Details/{TestData.L01}");
        Assert.Contains("15", Text(html));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_007_AddLearner()
    {
        var classId = await NewClassAsync(TestData.Gv01);
        var hv = await NewUserAsync();
        var c = await As(TestData.Admin);
        AssertRedirect(await c.PostFormAsync($"/Admin/Classes/Enroll/{classId}", new { userNames = hv }));
        Assert.Contains(hv, Text(await c.GetHtmlAsync($"/Admin/Classes/Details/{classId}")));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_CLS_008_DuplicateEnrollmentRejected()
    {
        var c = await As(TestData.Admin);
        var r = await c.PostFormAsync($"/Admin/Classes/Enroll/{TestData.L01}", new { userNames = TestData.Hv01 });
        var html = await c.FollowAsync(r);
        Assert.True(FlashExtensions.HasFlashError(html), "no 'already in class' message");
        Assert.Contains("đã có trong lớp", ClientFlowExtensions.Flash(html));
        Assert.Equal(1, await Db(db => db.ClassEnrollments.CountAsync(e => e.ClassId == TestData.L01 && e.LearnerId == TestData.Id(TestData.Hv01) && !e.IsDeleted)));
        await Assert.ThrowsAsync<DbUpdateException>(() => Db(async db =>
        {
            db.ClassEnrollments.Add(new ClassEnrollment { ClassId = TestData.L01, LearnerId = TestData.Id(TestData.Hv01) });
            return await db.SaveChangesAsync();
        }));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_009_LearnerSeesOnlyOwnClasses()
    {
        var html = Text(await (await As(TestData.Hv01)).GetHtmlAsync("/MyClasses"));
        Assert.Contains("L01", html);
        Assert.DoesNotContain("Lớp L02", html);
        Assert.DoesNotContain("Lớp L03", html);
        AssertBlocked(await (await As(TestData.Hv01)).GetAsync($"/MyClasses/Details/{TestData.L02}"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_CLS_010_OnlyLearnersCanBeEnrolled()
    {
        var classId = await NewClassAsync(TestData.Gv01);
        var c = await As(TestData.Admin);
        var r = await c.PostFormAsync($"/Admin/Classes/Enroll/{classId}", new { userNames = TestData.Gv03 });
        Assert.True(FlashExtensions.HasFlashError(await c.FollowAsync(r)));
        Assert.False(await Db(db => db.ClassEnrollments.AnyAsync(e => e.ClassId == classId && e.LearnerId == TestData.Id(TestData.Gv03))));
    }

    [Theory, Trait("Priority", "P1")]
    [InlineData("07:00", "09:20", 1, 3)]
    [InlineData("09:50", "12:10", 4, 6)]
    [InlineData("07:30", "10:30", 1, 4)]
    [InlineData("13:00", "16:00", 7, 9)]
    [InlineData("22:00", "23:00", 16, 16)]
    public void TC_CLS_011_TimetablePeriods(string start, string end, int first, int last) =>
        Assert.Equal((first, last), AppliedInformaticsTraining.Web.Services.Implementations.TimetableService.PeriodsOf(TimeOnly.Parse(start), TimeOnly.Parse(end)));

    [Fact, Trait("Priority", "P1")]
    public async Task TC_CLS_012_TimetableShowsOnlyOwnClasses()
    {
        var first = await Db(db => db.ClassSessions.Where(s => s.ClassId == TestData.L01).OrderBy(s => s.Date).Select(s => s.Date).FirstAsync());
        var hv = await As(TestData.Hv01);
        var week = await hv.GetHtmlAsync($"/MyClasses?week={first:yyyy-MM-dd}");
        Assert.Contains("tt-block", week);
        Assert.Contains("tt-block", await hv.GetHtmlAsync($"/MyClasses/Details/{TestData.L01}"));
        // a class of somebody else cannot be opened through the filter
        var all = await hv.GetHtmlAsync($"/MyClasses?view=list&classId={TestData.L02}");
        Assert.Contains($"/MyClasses/Details/{TestData.L01}", all);
        Assert.DoesNotContain($"/MyClasses/Details/{TestData.L02}\"", all);
        Assert.Contains($"/Instructor/Classes/Details/{TestData.L01}", await (await As(TestData.Gv01)).GetHtmlAsync("/Instructor/Classes?view=list"));
    }
}
