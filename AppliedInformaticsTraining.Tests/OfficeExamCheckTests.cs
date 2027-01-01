using AppliedInformaticsTraining.Web.OfficeExams;
using Xunit;

namespace AppliedInformaticsTraining.Tests;

/// <summary>Checks the automatic marking of the Office exams: a starter file scores 0, a solved file gets every task.</summary>
[Trait("Module", "M21")]
public class OfficeExamCheckTests
{
    public static TheoryData<string, int> Projects()
    {
        var data = new TheoryData<string, int>();
        foreach (var exam in OfficeExamCatalog.All)
            for (var i = 0; i < exam.Projects.Count; i++) data.Add(exam.Key, i);
        return data;
    }

    private static List<int> Passed(OfficeExam exam, OfficeProject project, Stream file)
    {
        var opened = OfficeExamCatalog.Open(exam.App, file);
        Assert.True(opened.Mentions(project.Anchor));
        return project.Tasks.Select((t, i) => (t, i)).Where(x => OfficeExamCatalog.Passes(x.t, opened)).Select(x => x.i + 1).ToList();
    }

    [Theory, MemberData(nameof(Projects))]
    public void Starter_file_scores_nothing(string key, int index)
    {
        var exam = OfficeExamCatalog.Find(key)!;
        using var file = new MemoryStream(exam.Projects[index].ReadStarter());
        Assert.Empty(Passed(exam, exam.Projects[index], file));
    }

    [Theory, MemberData(nameof(Projects))]
    public void Solved_file_scores_every_task(string key, int index)
    {
        var exam = OfficeExamCatalog.Find(key)!;
        var project = exam.Projects[index];
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "OfficeExamSolutions", project.File));
        Assert.Equal(Enumerable.Range(1, project.Tasks.Count), Passed(exam, project, file));
    }

    [Fact]
    public void Every_exam_has_five_projects_of_seven_tasks_and_unique_anchors()
    {
        foreach (var exam in OfficeExamCatalog.All)
        {
            Assert.Equal([7, 7, 7, 7, 7], exam.Projects.Select(p => p.Tasks.Count));
            Assert.All(exam.Projects.SelectMany(p => p.Tasks), t => Assert.InRange(t.Skill, 1, exam.Skills.Count));
            foreach (var p in exam.Projects)
            {
                using var file = new MemoryStream(p.ReadStarter());
                var opened = OfficeExamCatalog.Open(exam.App, file);
                Assert.Single(exam.Projects, other => opened.Mentions(other.Anchor));
            }
        }
    }

    [Fact]
    public void Broken_file_is_refused() =>
        Assert.Throws<InvalidDataException>(() => OfficeExamCatalog.Open(Web.Models.OfficeApp.Word, new MemoryStream([0x50, 0x4B, 3, 4, 9, 9, 9])));

    [Fact]
    public void Score_is_converted_to_a_scale_of_1000()
    {
        Assert.Equal(1000, OfficeExam.ScoreOf(35, 35));
        Assert.Equal(714, OfficeExam.ScoreOf(25, 35));
        Assert.Equal(686, OfficeExam.ScoreOf(24, 35));
    }
}
