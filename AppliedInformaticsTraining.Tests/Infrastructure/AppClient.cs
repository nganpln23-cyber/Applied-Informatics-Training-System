using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>
/// A browser-like client: keeps cookies, does not follow redirects (tests check them), and sends the antiforgery
/// token taken from a real page, exactly like the forms and scripts of the application do.
/// </summary>
public partial class AppClient
{
    private static readonly HtmlParser Parser = new();
    public HttpClient Http { get; }
    public string? UserName { get; private set; }

    public AppClient(HttpClient http) => Http = http;

    // ------------------------------------------------------------------ requests

    public Task<HttpResponseMessage> GetAsync(string url) => Http.GetAsync(url);

    public async Task<string> GetHtmlAsync(string url)
    {
        var r = await Http.GetAsync(url);
        return await r.Content.ReadAsStringAsync();
    }

    public async Task<IHtmlDocument> GetDocAsync(string url) => Parser.ParseDocument(await GetHtmlAsync(url));

    public static IHtmlDocument Parse(string html) => Parser.ParseDocument(html);

    /// <summary>Antiforgery token from a page of the app (default: a page every signed-in user can open).</summary>
    public async Task<string> TokenAsync(string? fromUrl = null)
    {
        fromUrl ??= UserName is null ? "/Account/Login" : "/Account/Profile";
        var html = await GetHtmlAsync(fromUrl);
        var m = TokenRegex().Match(html);
        if (!m.Success) throw new InvalidOperationException($"No antiforgery token on {fromUrl}");
        return WebUtility.HtmlDecode(m.Groups[1].Value);
    }

    /// <summary>POST a form with a valid antiforgery token (unless <paramref name="withToken"/> is false).</summary>
    public async Task<HttpResponseMessage> PostFormAsync(string url, IEnumerable<KeyValuePair<string, string?>> fields,
        bool withToken = true, string? tokenFrom = null)
    {
        var list = fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value ?? string.Empty)).ToList();
        if (withToken) list.Add(new("__RequestVerificationToken", await TokenAsync(tokenFrom)));
        return await Http.PostAsync(url, new FormUrlEncodedContent(list));
    }

    public Task<HttpResponseMessage> PostFormAsync(string url, object? fields = null, bool withToken = true, string? tokenFrom = null) =>
        PostFormAsync(url, ToPairs(fields), withToken, tokenFrom);

    public async Task<HttpResponseMessage> PostMultipartAsync(string url, MultipartFormDataContent content, string? tokenFrom = null)
    {
        content.Add(new StringContent(await TokenAsync(tokenFrom)), "__RequestVerificationToken");
        return await Http.PostAsync(url, content);
    }

    /// <summary>JSON POST with the token in the RequestVerificationToken header (as wwwroot/js/*.js do).</summary>
    public async Task<HttpResponseMessage> PostJsonAsync(string url, object body, bool withToken = true, string? tokenFrom = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        if (withToken) req.Headers.Add("RequestVerificationToken", await TokenAsync(tokenFrom));
        return await Http.SendAsync(req);
    }

    public static IEnumerable<KeyValuePair<string, string?>> ToPairs(object? fields) => fields switch
    {
        null => [],
        IEnumerable<KeyValuePair<string, string?>> p => p,
        _ => fields.GetType().GetProperties().Select(p => new KeyValuePair<string, string?>(
            p.Name.Replace("__", "."), Convert.ToString(p.GetValue(fields), System.Globalization.CultureInfo.InvariantCulture)))
    };

    // ------------------------------------------------------------------ sign in / out

    public async Task<HttpResponseMessage> LoginAsync(string user, string password)
    {
        var r = await PostFormAsync("/Account/Login", new { UserNameOrEmail = user, Password = password });
        if (r.StatusCode == HttpStatusCode.Redirect) UserName = user;
        return r;
    }

    public async Task LogoutAsync()
    {
        await PostFormAsync("/Account/Logout");
        UserName = null;
    }

    /// <summary>The page with its random antiforgery tokens removed, for checks that look for a short text in the whole page.</summary>
    public static string WithoutToken(string html) =>
        TokenRegex().Replace(html, m => m.Value.Replace(m.Groups[1].Value, ""));

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();
}

public static class ResponseExtensions
{
    public static string? Location(this HttpResponseMessage r) => r.Headers.Location?.OriginalString;

    public static bool IsRedirectTo(this HttpResponseMessage r, string fragment) =>
        (int)r.StatusCode is >= 300 and < 400 && (r.Location() ?? string.Empty).Contains(fragment, StringComparison.OrdinalIgnoreCase);

    /// <summary>403, 404, 400 or a redirect to login / access denied: the request did not get through.</summary>
    public static bool IsBlocked(this HttpResponseMessage r) =>
        r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
        || r.IsRedirectTo("/Account/Login") || r.IsRedirectTo("/Account/AccessDenied");

    public static Task<string> BodyAsync(this HttpResponseMessage r) => r.Content.ReadAsStringAsync();
}

public static class ClientFlowExtensions
{
    /// <summary>GETs the redirect target (flash messages are shown there) and returns its HTML.</summary>
    public static async Task<string> FollowAsync(this AppClient c, HttpResponseMessage r)
    {
        var loc = r.Location();
        if (loc is null) return await r.BodyAsync();
        return await c.GetHtmlAsync(loc);
    }

    /// <summary>The flash message (TempData Success/Error/Info) of a page, decoded.</summary>
    public static string Flash(string html)
    {
        var doc = AppClient.Parse(html);
        return string.Join(" | ", doc.QuerySelectorAll(".flash, .alert").Select(a => a.TextContent.Trim()));
    }
}

public static class FlashExtensions
{
    public static bool HasFlashError(string html) => html.Contains("flash-error", StringComparison.Ordinal);
    public static bool HasFlashSuccess(string html) => html.Contains("flash-success", StringComparison.Ordinal);
}
