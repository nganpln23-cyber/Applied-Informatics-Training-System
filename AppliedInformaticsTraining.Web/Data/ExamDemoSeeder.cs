using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Development-only demo content for Member 3 (runs when Seed:DemoData = true): a few published questions for the
/// demo topics, only when the question bank is still empty, and one published mock exam that uses them.
/// </summary>
public static class ExamDemoSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        if (await db.Exams.AnyAsync())
        {
            return;
        }

        var author = await userManager.FindByNameAsync("instructor1")
                     ?? (await userManager.GetUsersInRoleAsync("Admin")).FirstOrDefault();
        if (author is null)
        {
            return;
        }

        var topics = await db.Topics.Include(t => t.Module).ToListAsync();
        Topic? Find(string name) => topics.FirstOrDefault(t => t.Name == name);

        if (!await db.Questions.AnyAsync())
        {
            var bank = new (string Topic, QuestionDifficulty Level, string Text, string Explanation, (string Text, bool Ok)[] Options)[]
            {
                ("Text formatting", QuestionDifficulty.Easy, "Which shortcut makes the selected text bold in Microsoft Word?",
                    "Ctrl+B toggles bold. Ctrl+I is italic and Ctrl+U is underline.", [("Ctrl+B", true), ("Ctrl+I", false), ("Ctrl+U", false), ("Ctrl+E", false)]),
                ("Text formatting", QuestionDifficulty.Easy, "Which shortcut centres the current paragraph?",
                    "Ctrl+E centres, Ctrl+L aligns left, Ctrl+R aligns right and Ctrl+J justifies.", [("Ctrl+E", true), ("Ctrl+C", false), ("Ctrl+L", false), ("Ctrl+J", false)]),
                ("Text formatting", QuestionDifficulty.Medium, "Which of these are character (font) formatting options? Choose all that apply.",
                    "Superscript and small caps change characters. Line spacing and indentation are paragraph formatting.",
                    [("Superscript", true), ("Small caps", true), ("Line spacing", false), ("First-line indent", false)]),
                ("Styles and templates", QuestionDifficulty.Medium, "Why should you use heading styles instead of manual formatting?",
                    "Heading styles feed the navigation pane and the automatic table of contents, and keep formatting consistent.",
                    [("They allow an automatic table of contents", true), ("They make the file smaller", false), ("They are required for printing", false)]),
                ("Styles and templates", QuestionDifficulty.Hard, "Which file extension is a macro-enabled Word template?",
                    ".dotm is a macro-enabled template; .dotx is a template without macros; .docm is a macro-enabled document.",
                    [(".dotm", true), (".dotx", false), (".docm", false), (".docx", false)]),
                ("Basic formulas", QuestionDifficulty.Easy, "Which formula adds the values in cells A1 to A10?",
                    "SUM adds a range: =SUM(A1:A10).", [("=SUM(A1:A10)", true), ("=ADD(A1:A10)", false), ("=TOTAL(A1;A10)", false), ("=A1+A10", false)]),
                ("Basic formulas", QuestionDifficulty.Medium, "In =B2*$C$1, what happens to $C$1 when the formula is copied down?",
                    "The dollar signs make $C$1 an absolute reference, so it does not change when copied.",
                    [("It stays $C$1", true), ("It becomes $C$2", false), ("It becomes C2", false)]),
                ("Basic formulas", QuestionDifficulty.Hard, "Which formulas return the average of A1:A5? Choose all that apply.",
                    "AVERAGE(A1:A5) and SUM(A1:A5)/COUNT(A1:A5) give the same result for numeric cells.",
                    [("=AVERAGE(A1:A5)", true), ("=SUM(A1:A5)/COUNT(A1:A5)", true), ("=MEAN(A1:A5)", false), ("=AVG(A1:A5)", false)]),
                ("Lookup functions", QuestionDifficulty.Medium, "In VLOOKUP, what does the last argument FALSE mean?",
                    "FALSE (or 0) asks for an exact match; TRUE uses an approximate match on sorted data.",
                    [("Exact match", true), ("Approximate match", false), ("Search from the bottom", false)]),
                ("Lookup functions", QuestionDifficulty.Hard, "Which function can look up a value to the LEFT of the search column?",
                    "XLOOKUP (or INDEX/MATCH) can return a column to the left; VLOOKUP only returns columns to the right.",
                    [("XLOOKUP", true), ("VLOOKUP", false), ("HLOOKUP", false)]),
                ("Slide masters", QuestionDifficulty.Easy, "Where do you change the font of all slide titles at once in PowerPoint?",
                    "Formatting the title placeholder on the Slide Master changes every slide that uses it.",
                    [("Slide Master view", true), ("Normal view of each slide", false), ("Reading view", false)]),
                ("Slide masters", QuestionDifficulty.Medium, "Which items placed on the Slide Master appear on every slide? Choose all that apply.",
                    "Logos, footers and placeholders on the master are inherited by the layouts and slides.",
                    [("A company logo", true), ("The footer text", true), ("Speaker notes", false)]),
            };

            foreach (var item in bank)
            {
                var topic = Find(item.Topic);
                if (topic is null) continue;
                db.Questions.Add(new Question
                {
                    TopicId = topic.TopicId,
                    Content = item.Text,
                    Explanation = item.Explanation,
                    Difficulty = item.Level,
                    QuestionType = item.Options.Count(o => o.Ok) > 1 ? QuestionType.MultipleChoice : QuestionType.SingleChoice,
                    IsPublished = true,
                    CreatedById = author.Id,
                    AnswerOptions = item.Options.Select((o, i) => new AnswerOption { Content = o.Text, IsCorrect = o.Ok, DisplayOrder = i + 1 }).ToList()
                });
            }
            await db.SaveChangesAsync();
        }

        var rules = new List<ExamTopicRule>();
        void Rule(string topicName, int count)
        {
            if (Find(topicName) is { } t) rules.Add(new ExamTopicRule { TopicId = t.TopicId, QuestionCount = count });
        }
        Rule("Text formatting", 2);
        Rule("Basic formulas", 2);
        Rule("Slide masters", 1);

        // Only create the demo exam when the bank can really fill it.
        var ok = true;
        foreach (var r in rules)
        {
            ok &= await db.Questions.CountAsync(q => q.TopicId == r.TopicId && q.IsPublished) >= r.QuestionCount;
        }
        if (rules.Count == 0 || !ok)
        {
            return;
        }

        db.Exams.Add(new Exam
        {
            Title = "Office fundamentals - mock exam",
            Description = "A short demo exam with questions on Word, Excel and PowerPoint.",
            DurationMinutes = 10,
            PassScore = 60,
            QuestionCount = rules.Sum(r => r.QuestionCount),
            IsPublished = true,
            CreatedById = author.Id,
            Rules = rules,
            Status = ExamStatus.Published,
            PublishedById = author.Id,
            PublishedAt = DateTime.UtcNow,
            History = [new ExamReviewHistory { Action = ExamReviewAction.Published, FromStatus = ExamStatus.Draft, ToStatus = ExamStatus.Published, ActorId = author.Id, Note = "Dữ liệu demo" }]
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded the Member 3 demo exam.");
    }
}
