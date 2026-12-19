using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Validates an answer written in the online editor (a Quill Delta: {"ops":[{"insert":..., "attributes":{...}}]}).
/// Only text, the formatting attributes of the toolbar and embedded raster images are accepted, so the stored JSON
/// can be rendered by Quill (read-only) for the learner and the grader without any HTML coming from the learner.
/// </summary>
public static partial class OnlineAnswerHelper
{
    /// <summary>Maximum size of the stored Delta (images included). Below the 4 MB default form value limit.</summary>
    public const int MaxLength = 4_000_000;
    public const int MaxImages = 10;

    private static readonly HashSet<string> AllowedAttributes =
    [
        "bold", "italic", "underline", "strike", "header", "list", "indent", "align", "color", "background",
        "code-block", "blockquote", "link", "script"
    ];

    [GeneratedRegex(@"^data:image/(png|jpeg|gif|webp);base64,[A-Za-z0-9+/=]+$")]
    private static partial Regex ImageDataUrl();

    // Illustrations shipped with the site (wwwroot/images/lessons), usable in theory lessons.
    [GeneratedRegex(@"^/images/lessons/[a-z0-9-]+\.(png|jpg|jpeg|webp)$")]
    private static partial Regex LocalLessonImage();

    [GeneratedRegex(@"^(https?://|mailto:)", RegexOptions.IgnoreCase)]
    private static partial Regex SafeLink();

    [GeneratedRegex(@"^(#[0-9a-fA-F]{3,8}|[a-z]+|rgb\(\s*\d{1,3}\s*,\s*\d{1,3}\s*,\s*\d{1,3}\s*\))$")]
    private static partial Regex SafeColor();

    /// <summary>
    /// Returns (true, normalized JSON or null when the document is empty, plain-text length, null)
    /// or (false, null, 0, error message).
    /// </summary>
    public static (bool Ok, string? Json, int TextLength, string? Error) Validate(string? raw, bool allowLessonImages = false)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (true, null, 0, null);
        if (raw.Length > MaxLength)
            return (false, null, 0, "Nội dung quá lớn (tối đa khoảng 4 MB, kể cả ảnh). Hãy bớt ảnh hoặc dùng ảnh nhỏ hơn.");

        JsonNode? root;
        try { root = JsonNode.Parse(raw); }
        catch (JsonException) { return (false, null, 0, "Nội dung soạn thảo không hợp lệ."); }

        if (root?["ops"] is not JsonArray ops) return (false, null, 0, "Nội dung soạn thảo không hợp lệ.");

        var text = 0;
        var images = 0;
        var clean = new JsonArray();
        foreach (var node in ops)
        {
            if (node is not JsonObject op || op["insert"] is not { } insert)
                return (false, null, 0, "Nội dung soạn thảo không hợp lệ.");

            var outOp = new JsonObject();
            if (insert is JsonValue v && v.TryGetValue<string>(out var s))
            {
                text += s.Trim().Length;
                outOp["insert"] = s;
            }
            else if (insert is JsonObject embed && embed.Count == 1 && embed["image"] is JsonValue iv
                     && iv.TryGetValue<string>(out var src) && (ImageDataUrl().IsMatch(src) || (allowLessonImages && LocalLessonImage().IsMatch(src))))
            {
                if (++images > MaxImages) return (false, null, 0, $"Chỉ được chèn tối đa {MaxImages} ảnh.");
                outOp["insert"] = new JsonObject { ["image"] = src };
            }
            else
            {
                return (false, null, 0, "Nội dung chỉ được chứa chữ và ảnh (PNG, JPEG, GIF, WEBP).");
            }

            if (op["attributes"] is JsonObject attrs)
            {
                var a = new JsonObject();
                foreach (var (key, value) in attrs)
                {
                    if (!AllowedAttributes.Contains(key) || value is not JsonValue av) continue;
                    if (av.TryGetValue<string>(out var str))
                    {
                        if (key == "link" && !SafeLink().IsMatch(str)) continue;
                        if (key is "color" or "background" && !SafeColor().IsMatch(str)) continue;
                        if (str.Length > 200) continue;
                        a[key] = str;
                    }
                    else if (av.TryGetValue<bool>(out var b)) a[key] = b;
                    else if (av.TryGetValue<int>(out var n)) a[key] = n;
                }
                if (a.Count > 0) outOp["attributes"] = a;
            }
            clean.Add(outOp);
        }

        if (text == 0 && images == 0) return (true, null, 0, null);
        var json = new JsonObject { ["ops"] = clean }.ToJsonString();
        return (true, json, text, null);
    }
}
