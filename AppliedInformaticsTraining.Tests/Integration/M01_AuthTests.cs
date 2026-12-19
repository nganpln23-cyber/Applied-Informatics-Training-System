using System.Net;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>M01 - Đăng ký, đăng nhập, hồ sơ (AccountController).</summary>
[Trait("Module", "M01")]
public class M01_AuthTests(AppFixture app) : TestBase(app)
{
    private async Task<HttpResponseMessage> RegisterAsync(string userName, string email, string password, string? confirm = null,
        params KeyValuePair<string, string?>[] extra)
    {
        var fields = new List<KeyValuePair<string, string?>>
        {
            new("FullName", "Nguyễn Văn A"), new("UserName", userName), new("Email", email),
            new("Password", password), new("ConfirmPassword", confirm ?? password)
        };
        fields.AddRange(extra);
        return await Anonymous().PostFormAsync("/Account/Register", fields);
    }

    private Task<bool> UserExistsAsync(string userName) => Db(db => db.Users.AnyAsync(u => u.UserName == userName));

    private async Task<IList<string>> RolesOfAsync(string userName) =>
        await App.WithScopeAsync(async sp =>
        {
            var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
            return await users.GetRolesAsync((await users.FindByNameAsync(userName))!);
        });

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_001_ValidRegistrationCreatesLearner()
    {
        var r = await RegisterAsync("nguyenvana", "nguyenvana@test.local", "Abc@1234");
        AssertRedirect(r, "/Learner");
        Assert.Equal([AppRoles.Learner], await RolesOfAsync("nguyenvana"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_002_DuplicateEmailRejected()
    {
        var name = Unique("dupmail");
        var r = await RegisterAsync(name, "hv01@test.local", "Abc@1234");
        await AssertFormRejectedAsync(r, "email");
        Assert.False(await UserExistsAsync(name));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_003_DuplicateUserNameRejected()
    {
        var before = await Db(db => db.Users.CountAsync());
        var r = await RegisterAsync(TestData.Hv01, Unique("x") + "@test.local", "Abc@1234");
        await AssertFormRejectedAsync(r, "hv01");
        Assert.Equal(before, await Db(db => db.Users.CountAsync()));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_004_UserNameLength()
    {
        await AssertFormRejectedAsync(await RegisterAsync("abcd", "len4@test.local", "Abc@1234"));
        AssertRedirect(await RegisterAsync("abcde", "len5@test.local", "Abc@1234"));
        AssertRedirect(await RegisterAsync(new string('u', 30), "len30@test.local", "Abc@1234"));
        await AssertFormRejectedAsync(await RegisterAsync(new string('v', 31), "len31@test.local", "Abc@1234"));
        Assert.False(await UserExistsAsync("abcd"));
        Assert.False(await UserExistsAsync(new string('v', 31)));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_005_UserNameCharacters()
    {
        await AssertFormRejectedAsync(await RegisterAsync("nguyen van", "c1@test.local", "Abc@1234"));
        await AssertFormRejectedAsync(await RegisterAsync("nguyen-van", "c2@test.local", "Abc@1234"));
        AssertRedirect(await RegisterAsync("nguyen.van_1", "c3@test.local", "Abc@1234"));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_006_EmailFormatAndLength()
    {
        await AssertFormRejectedAsync(await RegisterAsync(Unique("mail"), "abc@", "Abc@1234"));
        // 254 characters: 64-char local part + '@' + 189-char domain made of labels <= 63
        var local = new string('a', 64);
        string Domain(int length)
        {
            var labels = new List<string>();
            var remaining = length - 5; // ".test"
            while (remaining > 0)
            {
                var size = Math.Min(60, remaining - (labels.Count > 0 ? 1 : 0));
                if (size <= 0) break;
                labels.Add(new string('b', size));
                remaining -= size + (labels.Count > 1 ? 1 : 0);
            }
            return string.Join('.', labels) + ".test";
        }
        var email254 = local + "@" + Domain(254 - 65);
        var email255 = local + "@" + Domain(255 - 65);
        Assert.Equal(254, email254.Length);
        Assert.Equal(255, email255.Length);
        AssertRedirect(await RegisterAsync(Unique("mail"), email254, "Abc@1234"));
        await AssertFormRejectedAsync(await RegisterAsync(Unique("mail"), email255, "Abc@1234"));
    }

    [Theory, Trait("Priority", "P1")]
    [InlineData("Abc@123", "8")]
    [InlineData("abc@1234", "hoa")]
    [InlineData("ABC@1234", "thường")]
    [InlineData("Abcd@efg", "số")]
    [InlineData("Abcd1234", "ký tự đặc biệt")]
    public async Task TC_AUTH_007_PasswordRules(string password, string ruleWord)
    {
        var name = Unique("pw");
        var body = await AssertFormRejectedAsync(await RegisterAsync(name, name + "@test.local", password));
        Assert.Contains(ruleWord, Text(body), StringComparison.OrdinalIgnoreCase);
        Assert.False(await UserExistsAsync(name));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_008_ConfirmPasswordMismatch()
    {
        var name = Unique("cf");
        var r = await RegisterAsync(name, name + "@test.local", "Abc@1234", "Abc@1235");
        var body = await AssertFormRejectedAsync(r, "không khớp");
        Assert.Matches("data-valmsg-for=\"ConfirmPassword\"[^>]*>[^<]*<?[^<]*không khớp|ConfirmPassword[\\s\\S]{0,400}không khớp",
            System.Net.WebUtility.HtmlDecode(body));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_009_RoleCannotBeChosenAtRegistration()
    {
        var form = await Anonymous().GetHtmlAsync("/Account/Register");
        Assert.DoesNotContain("name=\"Role\"", form);
        var admin = Unique("roleadm");
        var instr = Unique("roleins");
        AssertRedirect(await RegisterAsync(admin, admin + "@test.local", "Abc@1234", null, new KeyValuePair<string, string?>("Role", "Admin")));
        AssertRedirect(await RegisterAsync(instr, instr + "@test.local", "Abc@1234", null, new KeyValuePair<string, string?>("Role", "Instructor")));
        Assert.Equal([AppRoles.Learner], await RolesOfAsync(admin));
        Assert.Equal([AppRoles.Learner], await RolesOfAsync(instr));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_010_EachRoleLandsOnItsDashboard()
    {
        var a = Anonymous();
        AssertRedirect(await a.LoginAsync(TestData.Admin, TestData.Password), "/Admin");
        var g = Anonymous();
        AssertRedirect(await g.LoginAsync(TestData.Gv01, TestData.Password), "/Instructor");
        var h = Anonymous();
        AssertRedirect(await h.LoginAsync(TestData.Hv01, TestData.Password), "/Learner");
        await AssertOkAsync(await a.GetAsync("/Admin/Dashboard"));
        await AssertOkAsync(await g.GetAsync("/Instructor/Dashboard"));
        await AssertOkAsync(await h.GetAsync("/Learner"));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_011_WrongPasswordAndUnknownUserGiveSameMessage()
    {
        var victim = await NewUserAsync(AppRoles.Admin, "adm"); // own account so the lockout counter of admin01 is untouched
        var wrong = await AssertFormRejectedAsync(await Anonymous().LoginAsync(victim, "Sai@12345"));
        var unknown = await AssertFormRejectedAsync(await Anonymous().LoginAsync("khongtontai99", "Sai@12345"));
        static string Errors(string html) => string.Join("|", AppClient.Parse(html)
            .QuerySelectorAll(".validation-summary-errors li, .alert-danger, .field-validation-error").Select(e => e.TextContent.Trim()));
        Assert.Equal(Errors(wrong), Errors(unknown));
        Assert.NotEmpty(Errors(wrong));
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_012_LockoutAfterRepeatedFailures()
    {
        var user = await NewUserAsync();
        var max = await App.WithScopeAsync(sp => Task.FromResult(
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IdentityOptions>>().Value.Lockout.MaxFailedAccessAttempts));
        for (var i = 0; i < max; i++) await Anonymous().LoginAsync(user, "Sai@12345");
        var c = Anonymous();
        var r = await c.LoginAsync(user, TestData.Password);
        Assert.Null(c.UserName);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True(await Db(db => db.Users.Where(u => u.UserName == user).Select(u => u.LockoutEnd).FirstAsync()) > DateTimeOffset.UtcNow);
    }

    [Fact, Trait("Priority", "P1")]
    public async Task TC_AUTH_013_DeactivatedAccountCannotSignIn()
    {
        var user = await NewUserAsync();
        await Db(async db =>
        {
            var u = await db.Users.FirstAsync(x => x.UserName == user);
            u.IsActive = false;
            return await db.SaveChangesAsync();
        });
        var c = Anonymous();
        var body = await AssertFormRejectedAsync(await c.LoginAsync(user, TestData.Password), "ngừng kích hoạt");
        Assert.Null(c.UserName);
        Assert.Contains("ngừng kích hoạt", Text(body));
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_014_LogoutInvalidatesSession()
    {
        var hv = await NewUserAsync();
        var (cookie, c) = await CaptureAuthCookieAsync(hv);
        await AssertOkAsync(await c.GetAsync("/Progress"));
        await c.LogoutAsync();
        // 2) "Back" / reload: the page needs a login again
        Assert.True((await c.GetAsync("/Progress")).IsRedirectTo("/Account/Login"));
        // 3) Replay the request with the cookie captured before logout
        var raw = App.Factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false });
        var replay = new HttpRequestMessage(HttpMethod.Get, "/Progress");
        replay.Headers.Add("Cookie", cookie);
        var replayed = await raw.SendAsync(replay);
        Assert.True(replayed.IsRedirectTo("/Account/Login"), $"Old cookie still accepted after logout: {(int)replayed.StatusCode}");
    }

    private async Task<(string cookie, AppClient client)> CaptureAuthCookieAsync(string user)
    {
        var handler = new CookieCapturingHandler();
        var client = App.Factory.CreateDefaultClient(new Uri("https://localhost"), handler);
        var c = new AppClient(client);
        await c.LoginAsync(user, TestData.Password);
        return (handler.CookieHeader, c);
    }

    [Fact, Trait("Priority", "P2")]
    public async Task TC_AUTH_015_EditOwnProfileOnly()
    {
        var hv = await NewUserAsync();
        var other = await NewUserAsync();
        var otherBefore = await Db(db => db.Users.Where(u => u.UserName == other).Select(u => u.FullName).FirstAsync());
        var c = await As(hv);
        var r = await c.PostFormAsync("/Account/Profile", new { FullName = "Tên Mới Của Tôi", Email = hv + "@test.local" });
        AssertRedirect(r, "/Account/Profile");
        Assert.Equal("Tên Mới Của Tôi", await Db(db => db.Users.Where(u => u.UserName == hv).Select(u => u.FullName).FirstAsync()));
        // 2) try to change another user's profile by sending its Id
        var otherId = await UserIdAsync(other);
        await c.PostFormAsync("/Account/Profile", new { Id = otherId, UserName = other, FullName = "Bị Sửa Trộm", Email = other + "@test.local" });
        Assert.Equal(otherBefore, await Db(db => db.Users.Where(u => u.UserName == other).Select(u => u.FullName).FirstAsync()));
    }

    [Fact, Trait("Priority", "P3")]
    public async Task TC_AUTH_016_ForgotPasswordSameAnswer()
    {
        var known = await Anonymous().PostFormAsync("/Account/ForgotPassword", new { Email = "hv01@test.local" });
        var unknown = await Anonymous().PostFormAsync("/Account/ForgotPassword", new { Email = "khongco@test.local" });
        Assert.Equal(known.StatusCode, unknown.StatusCode);
        Assert.Equal(known.Location(), unknown.Location());
        AssertRedirect(known, "/Account/ForgotPasswordConfirmation");
    }
}

/// <summary>Remembers the cookies set by the server so a test can replay them later.</summary>
public class CookieCapturingHandler : DelegatingHandler
{
    private readonly CookieContainer _jar = new();
    public List<string> RawSetCookies { get; } = [];
    public string CookieHeader => _jar.GetCookieHeader(new Uri("https://localhost"));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var header = _jar.GetCookieHeader(request.RequestUri!);
        if (!string.IsNullOrEmpty(header)) request.Headers.Add("Cookie", header);
        var response = await base.SendAsync(request, ct);
        if (response.Headers.TryGetValues("Set-Cookie", out var values))
            foreach (var v in values) { RawSetCookies.Add(v); _jar.SetCookies(request.RequestUri!, v); }
        return response;
    }
}
