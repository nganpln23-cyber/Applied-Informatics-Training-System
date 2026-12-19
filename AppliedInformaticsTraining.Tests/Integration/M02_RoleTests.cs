using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M02 - Phân quyền và layout (AreaAuthorizationConvention, [Authorize], layouts).</summary>
[Trait("Module", "M02")]
public class M02_RoleTests(AppFixture app) : TestBase(app)
{
    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_001_AnonymousIsSentToLogin()
    {
        var c = Anonymous();
        foreach (var url in new[] { "/Admin/Users", "/Admin/Dashboard", "/Instructor/Questions", "/Instructor/Dashboard",
                     "/Examination/Take/1", "/Examination" })
        {
            var r = await c.GetAsync(url);
            Assert.True(r.IsRedirectTo("/Account/Login"), $"{url}: {(int)r.StatusCode} {r.Location()}");
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_002_LearnerCannotOpenAdminOrInstructorPages()
    {
        var c = await As(TestData.Hv01);
        foreach (var url in new[] { "/Admin/Users", "/Instructor/Questions" })
        {
            var r = await c.GetAsync(url);
            AssertBlocked(r);
            Assert.DoesNotContain("admin01@test.local", await r.BodyAsync());
            Assert.DoesNotContain("[Word] Câu hỏi kiểm thử", await r.BodyAsync());
        }
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_003_InstructorCannotOpenAdminPages()
    {
        var c = await As(TestData.Gv01);
        AssertBlocked(await c.GetAsync("/Admin/Users"));
        AssertBlocked(await c.GetAsync("/Admin/Modules"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_004_LearnerCannotCallAdminPosts()
    {
        var c = await As(TestData.Hv01);
        var enrollment = await Db(db => db.ClassEnrollments.Where(e => e.ClassId == TestData.L01 && !e.IsDeleted)
            .Select(e => e.EnrollmentId).FirstAsync());
        var modulesBefore = await Db(db => db.Modules.CountAsync());
        var tokenPage = "/Account/Profile";
        var posts = new (string Url, object Form)[]
        {
            ($"/Admin/Exams/Approve/{TestData.E01}", new { note = "x" }),
            ($"/Instructor/Exams/Approve/{TestData.E01}", new { note = "x" }),
            ("/Admin/Modules/Create", new { Name = "Module của học viên", IsActive = "true" }),
            ($"/Admin/Classes/SetLock/{TestData.L01}", new { mode = "Locked", reason = "x" }),
            ($"/Admin/Classes/RemoveLearner/{TestData.L01}", new { enrollmentId = enrollment, reason = "x" }),
        };
        foreach (var (url, form) in posts)
        {
            var r = await c.PostFormAsync(url, form, tokenFrom: tokenPage);
            Assert.True(r.IsBlocked(), $"{url}: {(int)r.StatusCode} {r.Location()}");
        }
        Assert.Equal(modulesBefore, await Db(db => db.Modules.CountAsync()));
        Assert.False(await Db(db => db.ClassEnrollments.Where(e => e.EnrollmentId == enrollment).Select(e => e.IsDeleted).FirstAsync()));
        Assert.Equal(ClassLockMode.Auto, await Db(db => db.Classes.Where(x => x.ClassId == TestData.L01).Select(x => x.LockMode).FirstAsync()));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_005_InstructorCannotOpenOtherClass()
    {
        var c = await As(TestData.Gv01);
        foreach (var url in new[]
                 {
                     $"/Instructor/Classes/Details/{TestData.L02}",
                     $"/Instructor/PracticeSets/Progress/{TestData.SetL02}",
                     $"/Instructor/PracticalExercises/Submissions/{TestData.PeL02}",
                 })
        {
            var r = await c.GetAsync(url);
            Assert.True(r.IsBlocked(), $"{url}: {(int)r.StatusCode}");
            Assert.DoesNotContain("hv03", await r.BodyAsync());
        }
        // Analytics filtered on L02 must not return L02 data
        var a = await c.GetAsync($"/Instructor/Analytics?ClassId={TestData.L02}");
        if (a.StatusCode == System.Net.HttpStatusCode.OK) Assert.DoesNotContain("hv03", await a.BodyAsync());
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_ROLE_006_LearnerCannotOpenOtherClassResources()
    {
        var hv01 = await As(TestData.Hv01);
        var attemptId = await ExamHelpers.StartAndSubmitAsync(App, hv01, TestData.E01);
        var c = await As(TestData.Hv03);
        foreach (var url in new[]
                 {
                     $"/Examination/Details/{TestData.E01}",
                     $"/PracticalTask/Details/{TestData.PeWord}",
                     $"/PracticalTask/Sample/{TestData.PeWord}",
                     $"/Examination/Result/{attemptId}",
                 })
        {
            var r = await c.GetAsync(url);
            Assert.True(r.IsBlocked(), $"{url}: {(int)r.StatusCode} {r.Location()}");
        }
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_ROLE_007_LayoutPerRole()
    {
        Assert.Contains("role-admin", await (await As(TestData.Admin)).GetHtmlAsync("/Admin/Dashboard"));
        Assert.Contains("role-instructor", await (await As(TestData.Gv01)).GetHtmlAsync("/Instructor/Dashboard"));
        Assert.Contains("role-learner", await (await As(TestData.Hv01)).GetHtmlAsync("/Learner"));
        Assert.Contains("class=\"auth\"", await Anonymous().GetHtmlAsync("/Account/Login"));
        Assert.Contains("class=\"auth\"", await Anonymous().GetHtmlAsync("/Account/Register"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_ROLE_008_MenuPerRoleAndNoDirectRemoveForInstructor()
    {
        var admin = await (await As(TestData.Admin)).GetHtmlAsync("/Admin/Dashboard");
        var instr = await (await As(TestData.Gv01)).GetHtmlAsync("/Instructor/Dashboard");
        var learner = await (await As(TestData.Hv01)).GetHtmlAsync("/Learner");
        Assert.Contains("href=\"/Admin/Users\"", admin);
        Assert.DoesNotContain("href=\"/Admin/Users\"", instr);
        Assert.DoesNotContain("href=\"/Admin/Users\"", learner);
        Assert.Contains("href=\"/Instructor/Questions\"", instr);
        Assert.DoesNotContain("href=\"/Instructor/Questions\"", learner);
        Assert.Contains("href=\"/Practice\"", learner);
        var details = await (await As(TestData.Gv01)).GetHtmlAsync($"/Instructor/Classes/Details/{TestData.L01}");
        Assert.DoesNotContain("/RemoveLearner/", details);
        Assert.Contains("/RequestRemoval/", details);
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_ROLE_009_FriendlyAccessDeniedPage()
    {
        var c = await As(TestData.Hv01);
        var r = await c.GetAsync("/Admin/Users");
        AssertRedirect(r, "/Account/AccessDenied");
        var html = await c.FollowAsync(r);
        Assert.Contains("href=\"/Account/Dashboard\"", html.Replace("/account/dashboard", "/Account/Dashboard"));
    }
}
