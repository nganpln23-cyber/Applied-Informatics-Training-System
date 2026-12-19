using System.Net;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using AppliedInformaticsTraining.Web.ViewModels.Classes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Shared helpers. Tests that change data create their own users / classes so they stay independent.</summary>
[Collection(AppCollection.Name)]
public abstract class TestBase(AppFixture app)
{
    protected AppFixture App { get; } = app;
    /// <summary>The app's clock; reset it with <c>using var _ = Clock.Use();</c> before moving it.</summary>
    protected TestClock Clock => App.Factory.Clock;
    private static int _seq;
    protected static string Unique(string prefix) => $"{prefix}{Interlocked.Increment(ref _seq):D3}{Random.Shared.Next(100, 999)}";

    protected Task<AppClient> As(string user, string? password = null) => App.LoginAsync(user, password);
    protected AppClient Anonymous() => App.Anonymous();

    protected Task<T> Db<T>(Func<ApplicationDbContext, Task<T>> work) => App.DbAsync(work);

    /// <summary>Creates an active user with the given role; returns the user name.</summary>
    protected async Task<string> NewUserAsync(string role = AppRoles.Learner, string prefix = "hvx")
    {
        var name = Unique(prefix);
        await App.WithScopeAsync(async sp =>
        {
            var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var u = new ApplicationUser { UserName = name, Email = name + "@test.local", FullName = "Người thử " + name, EmailConfirmed = true };
            var r = await users.CreateAsync(u, TestData.Password);
            if (!r.Succeeded) throw new InvalidOperationException(r.Errors.First().Description);
            await users.AddToRoleAsync(u, role);
        });
        return name;
    }

    protected Task<string> UserIdAsync(string userName) =>
        Db(db => db.Users.Where(u => u.UserName == userName).Select(u => u.Id).FirstAsync());

    /// <summary>Creates a running class of MH01 (or ended when <paramref name="ended"/>) taught by <paramref name="instructor"/>.</summary>
    protected Task<int> NewClassAsync(string instructor = TestData.Gv01, bool ended = false, params string[] learners) =>
        NewClassOnModuleAsync(TestData.MH01, instructor, ended, learners);

    protected async Task<int> NewClassOnModuleAsync(int moduleId, string instructor, bool ended, params string[] learners)
    {
        var code = Unique("C");
        var id = await App.WithScopeAsync(async sp =>
        {
            var classes = sp.GetRequiredService<IClassService>();
            var form = new ClassFormViewModel
            {
                Code = code, Name = "Lớp thử " + code, ModuleId = moduleId, InstructorId = TestData.Id(instructor),
                StartDate = DateTime.Today.AddDays(ended ? -90 : -7), EndDate = DateTime.Today.AddDays(ended ? -2 : 60),
                SessionCount = 15, StudyDays = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]
            };
            var (r, classId) = await classes.CreateAsync(form, TestData.Id(TestData.Admin));
            if (!r.Succeeded) throw new InvalidOperationException(r.Errors[0].Message);
            return classId;
        });
        foreach (var l in learners) await EnrollDirectAsync(id, l);
        return id;
    }

    /// <summary>Adds an enrollment straight in the database (also works for locked classes).</summary>
    protected async Task<int> EnrollDirectAsync(int classId, string learner)
    {
        var learnerId = await UserIdAsync(learner);
        return await Db(async db =>
        {
            var e = new ClassEnrollment { ClassId = classId, LearnerId = learnerId, EnrolledById = TestData.Id(TestData.Admin) };
            db.ClassEnrollments.Add(e);
            await db.SaveChangesAsync();
            return e.EnrollmentId;
        });
    }

    // ------------------------------------------------------------------ assertions

    protected static void AssertRedirect(HttpResponseMessage r, string? to = null)
    {
        Assert.True((int)r.StatusCode is >= 300 and < 400, $"Expected a redirect, got {(int)r.StatusCode}");
        if (to is not null) Assert.Contains(to, r.Location() ?? "", StringComparison.OrdinalIgnoreCase);
    }

    protected static async Task AssertOkAsync(HttpResponseMessage r)
    {
        Assert.True(r.StatusCode == HttpStatusCode.OK, $"Expected 200, got {(int)r.StatusCode} {r.Location()} {Shorten(await r.BodyAsync())}");
    }

    /// <summary>The form came back (200) with a validation message: the request was rejected.</summary>
    protected static async Task<string> AssertFormRejectedAsync(HttpResponseMessage r, string? message = null)
    {
        var body = await r.BodyAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, $"Expected the form back (200), got {(int)r.StatusCode} {r.Location()}");
        Assert.True(HasValidationError(body), "Expected a validation message on the page");
        if (message is not null) Assert.Contains(message, System.Net.WebUtility.HtmlDecode(body), StringComparison.OrdinalIgnoreCase);
        return body;
    }

    protected static bool HasValidationError(string html) =>
        System.Text.RegularExpressions.Regex.IsMatch(html, "class=\"[^\"]*(field-validation-error|validation-summary-errors)")
        || html.Contains("alert-danger", StringComparison.Ordinal);

    /// <summary>The form came back (200, no redirect to a success page): the data was not accepted. No message required.</summary>
    protected static void AssertNotAccepted(HttpResponseMessage r) =>
        Assert.True(r.StatusCode == HttpStatusCode.OK, $"Expected the form back (rejected), got {(int)r.StatusCode} {r.Location()}");

    protected static void AssertBlocked(HttpResponseMessage r) =>
        Assert.True(r.IsBlocked(), $"Expected the request to be blocked, got {(int)r.StatusCode} {r.Location()}");

    protected static string Shorten(string s) => s.Length > 300 ? s[..300] : s;

    protected static string Text(string html) => System.Net.WebUtility.HtmlDecode(AppClient.Parse(html).Body?.TextContent ?? "");
}
