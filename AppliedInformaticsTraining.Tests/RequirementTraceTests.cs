using System.Reflection;
using System.Text.RegularExpressions;
using AppliedInformaticsTraining.Tests.Infrastructure;

namespace AppliedInformaticsTraining.Tests;

/// <summary>Keeps docs/REQUIREMENTS.md honest: the test cases it names exist, and a requirement marked "Đạt" is backed by tests that run.</summary>
public partial class RequirementTraceTests
{
    private sealed record Requirement(string Code, string Status, string TestCell, List<string> TestCases);

    /// <summary>"TC-QB-001" -> true when the test runs, false when it is skipped.</summary>
    private static readonly Dictionary<string, bool> Tests = typeof(RequirementTraceTests).Assembly.GetTypes()
        .SelectMany(t => t.GetMethods())
        .Select(m => (Match: TestName().Match(m.Name), Fact: m.GetCustomAttribute<FactAttribute>()))
        .Where(x => x.Match.Success && x.Fact is not null)
        .GroupBy(x => $"TC-{x.Match.Groups[1].Value}-{x.Match.Groups[2].Value}")
        .ToDictionary(g => g.Key, g => g.Any(x => x.Fact!.Skip is null));

    private static List<Requirement> Load()
    {
        var file = Path.Combine(AppFixture.WebProjectDir(), "..", "docs", "REQUIREMENTS.md");
        return File.ReadLines(file)
            .Select(line => line.Split('|').Select(c => c.Trim()).ToArray())
            .Where(c => c.Length >= 7 && Code().IsMatch(c[1]))
            .Select(c => new Requirement(c[1], c[3], c[4], Expand(c[4]).ToList()))
            .ToList();
    }

    private static IEnumerable<string> Expand(string cell)
    {
        foreach (Match m in TestRange().Matches(cell))
        {
            var from = int.Parse(m.Groups[2].Value);
            var to = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : from;
            for (var i = from; i <= to; i++) yield return $"TC-{m.Groups[1].Value}-{i:000}";
        }
    }

    [Fact]
    public void Every_requirement_of_the_exam_paper_is_listed_once()
    {
        var codes = Load().Select(r => r.Code).ToList();
        Assert.Equal(codes.Distinct(), codes);
        Assert.Equal(10, codes.Count(c => c[0] == 'B'));   // Topic 11: 10 basic, 8 advanced, 3 roles
        Assert.Equal(8, codes.Count(c => c[0] == 'A'));
        Assert.Equal(3, codes.Count(c => c[0] == 'Q'));
    }

    [Fact]
    public void Named_test_cases_exist()
    {
        var missing = Load().SelectMany(r => r.TestCases.Where(t => !Tests.ContainsKey(t)).Select(t => $"{r.Code}: {t}"));
        Assert.Empty(missing);
    }

    [Fact]
    public void Requirements_marked_done_are_backed_by_running_tests()
    {
        var problems = new List<string>();
        foreach (var r in Load())
        {
            if (r.Status is not ("Đạt" or "Một phần" or "Chưa")) problems.Add($"{r.Code}: unknown status '{r.Status}'");
            if (r.Status != "Đạt") continue;
            if (r.TestCases.Count == 0 && r.TestCell != "Kiểm tra tay") problems.Add($"{r.Code}: no test case");
            problems.AddRange(r.TestCases.Where(t => Tests.TryGetValue(t, out var runs) && !runs).Select(t => $"{r.Code}: {t} is skipped"));
        }
        Assert.Empty(problems);
    }

    [GeneratedRegex(@"^TC_([A-Z0-9]+)_(\d{3})_")] private static partial Regex TestName();
    [GeneratedRegex(@"^[BAQTFDR]\d{2}$")] private static partial Regex Code();
    [GeneratedRegex(@"TC-([A-Z0-9]+)-(\d{3})(?:\.\.(\d{3}))?")] private static partial Regex TestRange();
}
