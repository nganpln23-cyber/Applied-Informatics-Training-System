using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Picks the illustration (wwwroot/images/study/*.svg), the colour tone and the badge letter for a module, topic, lesson or exercise.
/// Modules and topics are free text entered by the staff, so the choice is made from keywords (Vietnamese and English) with a neutral fallback.
/// </summary>
public static class StudyArt
{
    private static readonly string[] WordKeys = ["word", "văn bản", "document", "soạn thảo"];
    private static readonly string[] ExcelKeys = ["excel", "spreadsheet", "bảng tính", "trang tính", "sheet"];
    private static readonly string[] PowerPointKeys = ["powerpoint", "presentation", "trình chiếu", "trình bày", "slide"];

    /// <summary>The Office application a text is about, or null when it names none. The first text that matches wins.</summary>
    public static OfficeApp? App(params string?[] texts)
    {
        foreach (var text in texts)
        {
            if (Has(text, ExcelKeys)) return OfficeApp.Excel;
            if (Has(text, PowerPointKeys)) return OfficeApp.PowerPoint;
            if (Has(text, WordKeys)) return OfficeApp.Word;
        }
        return null;
    }

    /// <summary>CSS class with the colours of the application (study.css).</summary>
    public static string Tone(OfficeApp? app) => app switch
    {
        OfficeApp.Word => "tone-word",
        OfficeApp.Excel => "tone-excel",
        OfficeApp.PowerPoint => "tone-ppt",
        _ => "tone-mix"
    };

    /// <summary>Letter on the square badge: W / X / P, or the given number for other modules.</summary>
    public static string Badge(OfficeApp? app, int number) => app switch
    {
        OfficeApp.Word => "W",
        OfficeApp.Excel => "X",
        OfficeApp.PowerPoint => "P",
        _ => number.ToString("00")
    };

    /// <summary>Illustration of a topic, lesson or exercise. Give the most specific text first.</summary>
    public static string Image(OfficeApp? app, params string?[] texts) => Url(app switch
    {
        OfficeApp.Word when Any(texts, "style", "template", "heading", "mục lục", "kiểu", "mẫu") => "word-styles",
        OfficeApp.Word when Any(texts, "table", "layout", "bảng", "bố cục") => "word-table",
        OfficeApp.Word => "word-text",
        OfficeApp.Excel when Any(texts, "chart", "pivot", "biểu đồ") => "excel-chart",
        OfficeApp.Excel when Any(texts, "lookup", "tra cứu", "hàm if") => "excel-lookup",
        OfficeApp.Excel => "excel-formula",
        OfficeApp.PowerPoint when Any(texts, "animation", "transition", "hiệu ứng", "chuyển") => "ppt-animation",
        OfficeApp.PowerPoint => "ppt-slide",
        _ => "generic"
    });

    public static string Game(StudyGameType type) => Url(type switch
    {
        StudyGameType.Flashcard => "game-flashcard",
        StudyGameType.Matching => "game-matching",
        StudyGameType.FillBlank => "game-fill",
        StudyGameType.TrueFalse => "game-truefalse",
        _ => "game-ordering"
    });

    public static string Url(string name) => $"/images/study/{name}.svg";

    private static bool Any(string?[] texts, params string[] keys) => texts.Any(t => Has(t, keys));

    private static bool Has(string? text, string[] keys) =>
        text is not null && keys.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Dark banner at the top of a study page (Views/Shared/_StudyHero.cshtml).</summary>
public record StudyHeroModel(string Title, string Accent, string Lead, string Art, IReadOnlyList<(string Value, string Label)> Stats,
    string? ActionText = null, string? ActionUrl = null, string? SecondText = null, string? SecondUrl = null);
