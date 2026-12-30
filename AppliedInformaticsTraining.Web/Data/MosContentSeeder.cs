using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Study content that follows the MOS skill areas (Word, Excel, PowerPoint): topics, illustrated lessons, questions and mock exams.
/// The text lives in Data/Mos (embedded files). It is added to new and existing databases alike, once per module: as soon as a
/// module has a topic starting with "MOS " it is skipped, so later edits and deletions made in the app are never undone.
/// Existing rows are never changed or removed.
/// </summary>
public static partial class MosContentSeeder
{
    public const string TopicPrefix = "MOS ";

    /// <summary>One Office application: where its module is found, its files, and how many questions of each topic a mock exam takes.</summary>
    private sealed record Pack(string App, string File, string[] ModuleKeys, string ExamCode, string ClassCode, DayOfWeek[] Days, string Room, int[] MockCounts);

    private static readonly Pack[] Packs =
    [
        new("Word", "word", ["Word"], "MO-110", "MOS-W01", [DayOfWeek.Monday, DayOfWeek.Thursday], "P.A203", [8, 8, 8, 3, 5, 3]),
        new("Excel", "excel", ["Spreadsheet", "Excel"], "MO-210", "MOS-E01", [DayOfWeek.Tuesday, DayOfWeek.Friday], "P.A204", [7, 8, 6, 9, 5]),
        new("PowerPoint", "ppt", ["Presentation", "PowerPoint"], "MO-310", "MOS-P01", [DayOfWeek.Wednesday, DayOfWeek.Saturday], "P.A205", [8, 5, 10, 7, 5]),
    ];

    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var admin = (await userManager.GetUsersInRoleAsync("Admin")).FirstOrDefault();
        var instructor = await userManager.FindByNameAsync("instructor1");
        var author = instructor ?? admin;
        if (author is null) return;

        foreach (var pack in Packs)
        {
            var modules = await db.Modules.Where(m => m.IsActive).OrderBy(m => m.ModuleId).ToListAsync();
            var module = modules.FirstOrDefault(m => pack.ModuleKeys.Any(k => m.Name.Contains(k, StringComparison.OrdinalIgnoreCase)));
            if (module is null || await db.Topics.AnyAsync(t => t.ModuleId == module.ModuleId && t.Name.StartsWith(TopicPrefix))) continue;

            await using var tx = await db.Database.BeginTransactionAsync();
            var (topics, lessons, questions) = await AddContentAsync(db, pack, module.ModuleId, author.Id);
            var exams = AddExams(db, pack, topics, questions, author.Id);
            await db.SaveChangesAsync();
            if (instructor != null) await PublishToClassAsync(db, userManager, pack, module.ModuleId, exams, instructor.Id, (admin ?? instructor).Id);
            await tx.CommitAsync();
            logger.LogInformation("Seeded MOS {App}: {Topics} topics, {Lessons} lessons, {Questions} questions, {Exams} exams.",
                pack.App, topics.Count, lessons, questions.Values.Sum(q => q.Count), exams.Count);
        }
    }

    private static async Task<(List<Topic> Topics, int Lessons, Dictionary<Topic, List<Question>> Questions)> AddContentAsync(
        ApplicationDbContext db, Pack pack, int moduleId, string authorId)
    {
        var order = await db.Topics.Where(t => t.ModuleId == moduleId).MaxAsync(t => (int?)t.DisplayOrder) ?? 0;
        var topics = new List<Topic>();
        var lessonCount = 0;
        foreach (var (name, lessons) in ParseLessons(Read($"{pack.File}-lessons.md")))
        {
            var topic = new Topic
            {
                ModuleId = moduleId, Name = name, DisplayOrder = ++order, IsActive = true,
                Description = $"Nhóm kỹ năng theo đề cương MOS {pack.App}."
            };
            topics.Add(topic);
            db.Topics.Add(topic);
            for (var i = 0; i < lessons.Count; i++)
            {
                var lesson = lessons[i];
                db.Lessons.Add(new Lesson
                {
                    Topic = topic, Title = lesson.Title, Summary = lesson.Summary, DisplayOrder = i + 1, IsPublished = true, CreatedById = authorId,
                    Slides = lesson.Slides.Select((s, n) => new LessonSlide { DisplayOrder = n + 1, Title = s.Title, Content = s.Delta }).ToList()
                });
                lessonCount++;
            }
        }

        var questions = topics.ToDictionary(t => t, _ => new List<Question>());
        foreach (var (name, items) in ParseQuestions(Read($"{pack.File}-questions.txt")))
        {
            var topic = topics.Single(t => t.Name == name);
            foreach (var q in items)
            {
                q.Topic = topic;
                q.CreatedById = authorId;
                questions[topic].Add(q);
                db.Questions.Add(q);
            }
        }
        await db.SaveChangesAsync();
        return (topics, lessonCount, questions);
    }

    private static List<Exam> AddExams(ApplicationDbContext db, Pack pack, List<Topic> topics, Dictionary<Topic, List<Question>> bank, string authorId)
    {
        const string note = "Câu hỏi trắc nghiệm tự soạn, không phải đề thi thật.";
        var exams = new List<Exam>();

        // Two mock exams without a common question: questions alternate between them, topic by topic.
        for (var set = 0; set < 2; set++)
        {
            var picked = pack.MockCounts.SelectMany((n, t) => bank[topics[t]].Where((_, i) => i % 2 == set).Take(n)).ToList();
            var exam = NewExam($"MOS {pack.App}: Đề mô phỏng {set + 1}",
                $"{picked.Count} câu, 50 phút, đạt từ 70%, chia câu theo nhóm kỹ năng của {pack.ExamCode}. {note}", 50, picked.Count, authorId);
            exam.SelectionMode = ExamSelectionMode.Manual;
            exam.Questions = picked.Select((q, i) => new ExamQuestion { Question = q, DisplayOrder = i + 1 }).ToList();
            exams.Add(exam);
        }

        // Random exams: a different selection on every attempt.
        exams.Add(Random($"MOS {pack.App}: Ôn nhanh 20 câu", "Mỗi lần làm là một đề khác, lấy từ mọi nhóm kỹ năng. " + note, 25,
            pack.MockCounts.Select((_, t) => (topics[t], 20 / pack.MockCounts.Length + (t < 20 % pack.MockCounts.Length ? 1 : 0)))));
        if (pack.App == "Excel")
        {
            exams.Add(Random("MOS Excel: Kiểm tra bộ hàm", "20 câu về hàm: 10 câu cấp Associate, 10 câu cấp Expert. " + note, 30,
                [(topics[3], 10), (topics[5], 10)]));
        }

        db.Exams.AddRange(exams);
        return exams;

        Exam Random(string title, string description, int minutes, IEnumerable<(Topic Topic, int Count)> rules)
        {
            var list = rules.Select(r => new ExamTopicRule { TopicId = r.Topic.TopicId, QuestionCount = r.Count }).ToList();
            var exam = NewExam(title, description, minutes, list.Sum(r => r.QuestionCount), authorId);
            exam.Rules = list;
            return exam;
        }
    }

    private static Exam NewExam(string title, string description, int minutes, int count, string authorId) => new()
    {
        Title = title, Description = description, DurationMinutes = minutes, QuestionCount = count, PassScore = 70,
        IsPublished = true, Status = ExamStatus.Published, CreatedById = authorId, PublishedById = authorId, PublishedAt = DateTime.UtcNow,
        History = [new ExamReviewHistory { Action = ExamReviewAction.Published, FromStatus = ExamStatus.Draft, ToStatus = ExamStatus.Published, ActorId = authorId, Note = "Nội dung MOS có sẵn" }]
    };

    /// <summary>
    /// Learners only see content of the modules of their classes. The exams go to the running demo class of the module
    /// (THVP-K..), or to a new class with the demo learners when the module has none.
    /// </summary>
    private static async Task PublishToClassAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, Pack pack, int moduleId,
        List<Exam> exams, string instructorId, string adminId)
    {
        var today = DateTime.Today;
        var target = await db.Classes.Where(c => c.ModuleId == moduleId && c.EndDate >= today && (c.Code == pack.ClassCode || c.Code.StartsWith("THVP-K")))
            .OrderBy(c => c.ClassId).FirstOrDefaultAsync();
        if (target is null)
        {
            if (await db.Classes.AnyAsync(c => c.Code == pack.ClassCode)) return;
            var end = today.AddMonths(6);
            target = new CourseClass
            {
                Code = pack.ClassCode, Name = $"Luyện thi MOS {pack.App}", ModuleId = moduleId, InstructorId = instructorId, CreatedById = adminId,
                StartDate = today, EndDate = end, SessionCount = 15, StudyDays = ClassService.FormatDays([.. pack.Days])
            };
            var dates = ClassService.BuildSchedule(today, end, 15, [.. pack.Days]);
            for (var i = 0; i < dates.Count; i++)
            {
                target.Sessions.Add(new ClassSession
                {
                    SessionNumber = i + 1, Date = dates[i], StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(16, 0), Room = pack.Room, Content = $"Buổi {i + 1}"
                });
            }
            for (var i = 1; i <= 5; i++)
            {
                if (await userManager.FindByNameAsync($"learner{i}") is { } learner)
                    target.Enrollments.Add(new ClassEnrollment { LearnerId = learner.Id, EnrolledById = adminId });
            }
            db.Classes.Add(target);
            await db.SaveChangesAsync();
        }
        foreach (var exam in exams) db.ExamClasses.Add(new ExamClass { ExamId = exam.ExamId, ClassId = target.ClassId, AssignedById = adminId });
        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ content files

    private static string Read(string file)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".Mos." + file, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    private static IEnumerable<string> Lines(string text) => text.Split('\n').Select(l => l.TrimEnd('\r', ' '));

    internal sealed record SlideDraft(string Title, string Delta);
    internal sealed record LessonDraft(string Title, string Summary, List<SlideDraft> Slides);

    /// <summary>"@topic name", "# title | summary", "### slide title", then the slide text (see <see cref="ToDelta"/>).</summary>
    internal static List<(string Topic, List<LessonDraft> Lessons)> ParseLessons(string text)
    {
        var result = new List<(string, List<LessonDraft>)>();
        string? slide = null;
        var body = new List<string>();
        void Flush()
        {
            if (slide != null) result[^1].Item2[^1].Slides.Add(new SlideDraft(slide, ToDelta(body)));
            slide = null;
            body.Clear();
        }
        foreach (var line in Lines(text))
        {
            if (line.StartsWith("@topic ")) { Flush(); result.Add((line[7..], [])); }
            else if (line.StartsWith("# "))
            {
                Flush();
                var parts = line[2..].Split(" | ", 2);
                result[^1].Item2.Add(new LessonDraft(parts[0], parts[1], []));
            }
            else if (line.StartsWith("### ")) { Flush(); slide = line[4..]; }
            else if (line.Length > 0) body.Add(line);
        }
        Flush();
        return result;
    }

    /// <summary>"@topic name", then per question: "E|M|H text", "* right answer", "- wrong answer", "> explanation".</summary>
    internal static List<(string Topic, List<Question> Questions)> ParseQuestions(string text)
    {
        var result = new List<(string, List<Question>)>();
        var number = 0;
        foreach (var line in Lines(text).Where(l => l.Length > 0))
        {
            if (line.StartsWith("@topic ")) { result.Add((line[7..], [])); continue; }
            var (mark, value) = (line[0], line[2..]);
            var list = result[^1].Item2;
            switch (mark)
            {
                case 'E' or 'M' or 'H':
                    list.Add(new Question
                    {
                        Content = value, IsPublished = true, QuestionType = QuestionType.SingleChoice,
                        Difficulty = mark switch { 'E' => QuestionDifficulty.Easy, 'M' => QuestionDifficulty.Medium, _ => QuestionDifficulty.Hard }
                    });
                    break;
                case '*' or '-':
                    list[^1].AnswerOptions.Add(new AnswerOption { Content = value, IsCorrect = mark == '*' });
                    break;
                case '>':
                    // The file lists the right answers first; mix them the same way on every machine.
                    var q = list[^1];
                    q.Explanation = value;
                    var options = q.AnswerOptions.ToArray();
                    new Random(++number).Shuffle(options);
                    for (var i = 0; i < options.Length; i++) options[i].DisplayOrder = i + 1;
                    q.AnswerOptions = options.ToList();
                    if (options.Count(o => o.IsCorrect) > 1) q.QuestionType = QuestionType.MultipleChoice;
                    break;
                default:
                    throw new FormatException($"Dòng không hợp lệ trong tệp câu hỏi MOS: {line}");
            }
        }
        return result;
    }

    /// <summary>Small Markdown subset to Quill Delta: paragraphs, "- " and "1. " lists, **bold**, `code`, ![](image name).</summary>
    internal static string ToDelta(IEnumerable<string> lines)
    {
        var ops = new List<object>();
        foreach (var line in lines)
        {
            if (ImageLine().Match(line) is { Success: true } img)
            {
                ops.Add(new { insert = new { image = $"/images/lessons/{img.Groups[1].Value}.png" } });
                ops.Add(new { insert = "\n" });
                continue;
            }
            var (text, list) = line.StartsWith("- ") ? (line[2..], "bullet")
                : OrderedLine().Match(line) is { Success: true } o ? (line[o.Length..], "ordered") : (line, null);
            foreach (var part in InlineMark().Split(text).Where(p => p.Length > 0))
            {
                if (part.Length > 4 && part.StartsWith("**") && part.EndsWith("**"))
                    ops.Add(new { insert = part[2..^2], attributes = new { bold = true } });
                else if (part.Length > 2 && part[0] == '`' && part[^1] == '`')
                    ops.Add(new { insert = part[1..^1], attributes = new { background = "#eef2ff", color = "#4338ca" } });
                else ops.Add(new { insert = part });
            }
            ops.Add(list is null ? new { insert = "\n" } : new { insert = "\n", attributes = new { list } });
        }
        return JsonSerializer.Serialize(new { ops }, DeltaJson);
    }

    // Keep Vietnamese letters readable in the database, like the editor does.
    private static readonly JsonSerializerOptions DeltaJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [GeneratedRegex(@"^!\[\]\(([a-z0-9-]+)\)$")]
    private static partial Regex ImageLine();

    [GeneratedRegex(@"^\d+\. ")]
    private static partial Regex OrderedLine();

    [GeneratedRegex(@"(\*\*.+?\*\*|`[^`]+`)")]
    private static partial Regex InlineMark();
}
