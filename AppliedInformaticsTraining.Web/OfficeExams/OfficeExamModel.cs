using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.OfficeExams;

/// <summary>One thing to do in a project file. <see cref="Check"/> looks at the saved file and says whether it was done.</summary>
public sealed record OfficeTask(int Skill, string Text, string HowTo, Func<OfficePackage, bool> Check);

/// <summary>One file of an exam. <paramref name="Anchor"/>: a text of the starter file that no task changes, to recognise the file.</summary>
public sealed record OfficeProject(string Title, string Intro, string File, string Anchor, IReadOnlyList<OfficeTask> Tasks)
{
    /// <summary>Reads the starter file (embedded, Data/Mos/Projects).</summary>
    public byte[] ReadStarter()
    {
        using var stream = typeof(OfficeProject).Assembly.GetManifestResourceStream("OfficeExam/" + File) ?? throw new FileNotFoundException(File);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}

/// <summary>An exam done in the real Office application: several projects, one time limit, checked automatically.</summary>
public sealed record OfficeExam(string Key, OfficeApp App, string Title, string Code, IReadOnlyList<string> Skills, IReadOnlyList<OfficeProject> Projects)
{
    public const int DurationMinutes = 50;
    public const int MaxScore = 1000;
    public const int PassScore = 700;

    public int TaskCount => Projects.Sum(p => p.Tasks.Count);
    public static int ScoreOf(int done, int total) => total == 0 ? 0 : (int)Math.Round(MaxScore * (double)done / total, MidpointRounding.AwayFromZero);
}

public static class OfficeExamCatalog
{
    public static readonly IReadOnlyList<OfficeExam> All = [WordExam.Create(), ExcelExam.Create(), PowerPointExam.Create()];

    public static OfficeExam? Find(string? key) => All.FirstOrDefault(e => e.Key == key);

    /// <exception cref="InvalidDataException">Not a readable Office file.</exception>
    public static OfficePackage Open(OfficeApp app, Stream stream) => app switch
    {
        OfficeApp.Excel => new ExcelFile(stream),
        OfficeApp.PowerPoint => new PowerPointFile(stream),
        _ => new WordFile(stream)
    };

    /// <summary>A task whose object is missing from the file (deleted by the learner) counts as not done.</summary>
    public static bool Passes(OfficeTask task, OfficePackage? file)
    {
        if (file is null) return false;
        try { return task.Check(file); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NullReferenceException or FormatException or InvalidDataException or KeyNotFoundException or OverflowException)
        {
            return false;
        }
    }
}
