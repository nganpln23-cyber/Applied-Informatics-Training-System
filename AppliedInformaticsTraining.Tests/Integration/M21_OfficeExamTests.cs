using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using AppliedInformaticsTraining.Tests.Infrastructure;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.OfficeExams;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Tests.Integration;

/// <summary>Exams done in Office files: start, download, upload, deadline, marking and who may see what.</summary>
[Trait("Module", "M21")]
public class M21_OfficeExamTests(AppFixture app) : TestBase(app)
{
    private static readonly OfficeExam Exam = OfficeExamCatalog.Find("excel-1")!;

    private async Task<(AppClient Client, string User)> LearnerAsync(string instructor = TestData.Gv01, bool ended = false)
    {
        var name = await NewUserAsync();
        await NewClassAsync(instructor, ended, name);
        return (await As(name), name);
    }

    private static async Task<int> StartAsync(AppClient c)
    {
        var r = await c.PostFormAsync($"/OfficeExam/Start/{Exam.Key}");
        AssertRedirect(r, "/OfficeExam/Take/");
        return int.Parse(Regex.Match(r.Location()!, @"Take/(\d+)").Groups[1].Value);
    }

    private static Task<HttpResponseMessage> UploadAsync(AppClient c, int id, int project, byte[] content, string name = "bai-lam.xlsx")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return c.PostMultipartAsync($"/OfficeExam/Upload/{id}", new MultipartFormDataContent { { new StringContent(project.ToString()), "project" }, { file, "file", name } });
    }

    private static byte[] Solved(int project) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "OfficeExamSolutions", Exam.Projects[project - 1].File));

    private Task<Web.Models.OfficeExamAttempt> RowAsync(int id) => Db(db => db.OfficeExamAttempts.Include(a => a.Files).AsNoTracking().FirstAsync(a => a.Id == id));

    [Fact]
    public async Task Learner_downloads_uploads_and_gets_a_score()
    {
        var (c, _) = await LearnerAsync();
        Assert.Contains(Exam.Title, Text(await c.GetHtmlAsync("/OfficeExam")));
        var id = await StartAsync(c);
        Assert.Equal(id, await StartAsync(c)); // a second click continues the same attempt

        var starter = await c.GetAsync($"/OfficeExam/Starter/{id}?project=2");
        Assert.Equal(Exam.Projects[1].ReadStarter(), await starter.Content.ReadAsByteArrayAsync());

        // The page never tells how a task is done or whether it is right while the exam is running.
        Assert.DoesNotContain(WebUtility.HtmlEncode(Exam.Projects[0].Tasks[2].HowTo), await c.GetHtmlAsync($"/OfficeExam/Take/{id}"));

        AssertRedirect(await UploadAsync(c, id, 1, Exam.Projects[0].ReadStarter()), "#du-an-1");
        AssertRedirect(await UploadAsync(c, id, 1, Solved(1)));  // replaces the first upload
        AssertRedirect(await UploadAsync(c, id, 2, Solved(2)));
        AssertRedirect(await UploadAsync(c, id, 3, Exam.Projects[2].ReadStarter()));
        Assert.Equal(3, (await RowAsync(id)).Files.Count);
        AssertBlocked(await c.GetAsync($"/OfficeExam/Result/{id}"));

        AssertRedirect(await c.PostFormAsync($"/OfficeExam/Submit/{id}"), "/OfficeExam/Result/");
        var row = await RowAsync(id);
        Assert.Equal((14, 35, 400, false), (row.CorrectTasks, row.TotalTasks, row.Score, row.IsAutoSubmitted));
        Assert.Contains("14/35", Text(await c.GetHtmlAsync($"/OfficeExam/Result/{id}")));

        // Closed: nothing more is accepted and submitting again changes nothing.
        await UploadAsync(c, id, 4, Solved(4));
        await c.PostFormAsync($"/OfficeExam/Submit/{id}");
        row = await RowAsync(id);
        Assert.Equal((3, 400), (row.Files.Count, row.Score));
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/OfficeExam/Starter/{id}?project=1")).StatusCode);
    }

    [Fact]
    public async Task Upload_refuses_the_file_of_another_project_and_files_that_are_not_excel()
    {
        var (c, _) = await LearnerAsync();
        var id = await StartAsync(c);
        AssertRedirect(await UploadAsync(c, id, 1, Solved(2)), "#du-an-1");
        var page = await c.GetHtmlAsync($"/OfficeExam/Take/{id}");
        Assert.Contains("không phải tệp của dự án 1", ClientFlowExtensions.Flash(page));
        await UploadAsync(c, id, 1, Solved(1), "bai-lam.docx");
        await UploadAsync(c, id, 1, [0x50, 0x4B, 0x03, 0x04, 1, 2, 3, 4]);
        await UploadAsync(c, id, 9, Solved(1));
        Assert.Empty((await RowAsync(id)).Files);
    }

    [Fact]
    public async Task Time_up_marks_what_was_uploaded()
    {
        using var clock = Clock.Use();
        var (c, _) = await LearnerAsync();
        var id = await StartAsync(c);
        await UploadAsync(c, id, 5, Solved(5));
        Clock.Advance(TimeSpan.FromMinutes(OfficeExam.DurationMinutes + 1));
        await UploadAsync(c, id, 1, Solved(1));
        await App.WithScopeAsync(sp => ((Web.Services.Interfaces.IOfficeExamService)sp.GetService(typeof(Web.Services.Interfaces.IOfficeExamService))!).SubmitExpiredAsync());
        var row = await RowAsync(id);
        Assert.True(row.IsAutoSubmitted);
        Assert.Equal((7, 200, row.DeadlineAt), (row.CorrectTasks, row.Score, row.SubmittedAt!.Value));
    }

    [Fact]
    public async Task Attempts_are_private_and_staff_see_only_their_own_classes()
    {
        var (owner, user) = await LearnerAsync();
        var (other, _) = await LearnerAsync();
        var id = await StartAsync(owner);
        await UploadAsync(owner, id, 1, Solved(1));
        AssertBlocked(await other.GetAsync($"/OfficeExam/Take/{id}"));
        AssertBlocked(await other.GetAsync($"/OfficeExam/Starter/{id}?project=1"));
        AssertBlocked(await other.PostFormAsync($"/OfficeExam/Submit/{id}"));
        await UploadAsync(other, id, 2, Solved(2));
        Assert.Single((await RowAsync(id)).Files);
        await owner.PostFormAsync($"/OfficeExam/Submit/{id}");
        AssertBlocked(await other.GetAsync($"/OfficeExam/Result/{id}"));
        AssertBlocked(await owner.GetAsync("/Instructor/OfficeExams"));

        foreach (var (staff, area) in new[] { (TestData.Gv01, "Instructor"), (TestData.Admin, "Admin") })
        {
            var s = await As(staff);
            Assert.Contains(user, Text(await s.GetHtmlAsync($"/{area}/OfficeExams?search={user}")));
            await AssertOkAsync(await s.GetAsync($"/{area}/OfficeExams/Attempt/{id}"));
            var file = await s.GetAsync($"/{area}/OfficeExams/Download/{id}?project=1");
            Assert.Equal(Solved(1), await file.Content.ReadAsByteArrayAsync());
        }
        var stranger = await As(TestData.Gv03);
        Assert.DoesNotContain("Người thử " + user, Text(await stranger.GetHtmlAsync($"/Instructor/OfficeExams?search={user}")));
        AssertBlocked(await stranger.GetAsync($"/Instructor/OfficeExams/Attempt/{id}"));
        AssertBlocked(await stranger.GetAsync($"/Instructor/OfficeExams/Download/{id}?project=1"));
    }

    [Fact]
    public async Task Without_an_open_class_the_exam_does_not_start()
    {
        var (locked, _) = await LearnerAsync(ended: true);
        var none = await As(await NewUserAsync());
        foreach (var c in new[] { locked, none }) AssertRedirect(await c.PostFormAsync($"/OfficeExam/Start/{Exam.Key}"), "/OfficeExam");
        Assert.False(await Db(async db => { var ids = new[] { locked.UserName, none.UserName }; return await db.OfficeExamAttempts.AnyAsync(a => ids.Contains(a.Learner!.UserName)); }));
    }
}
