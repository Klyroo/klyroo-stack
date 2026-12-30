using System.Net;
using System.Text.RegularExpressions;

namespace Klyroo.Playground.Prerender;

/// <summary>Puts the HTML of a page into the published index.html.</summary>
internal static partial class Page
{
    /// <param name="shell">The published index.html.</param>
    /// <param name="rendered">What the page renders in the head and in the body.</param>
    /// <param name="description">The description of the page for search engines and link previews; null keeps the one of the home page.</param>
    public static string Fill(string shell, (string Head, string Body) rendered, string? description)
    {
        // The page brings its own title. Its styles go last, like Blazor adds them: they override app.css.
        var html = Replace(Title(), shell, "");
        html = Replace(HeadEnd(), html, rendered.Head + "\n</head>");
        html = Replace(AppContent(), html, $"<div id=\"app\">{rendered.Body}</div>\n    <div id=\"blazor-error-ui\"");
        return description is null ? html : Replace(Description(), html, $"<meta name=\"description\" content=\"{WebUtility.HtmlEncode(description)}\" />");
    }

    // A change of index.html that leaves nothing to replace stops the publish instead of leaving pages empty.
    private static string Replace(Regex part, string html, string by) =>
        part.Count(html) == 1 ? part.Replace(html, _ => by) : throw new InvalidOperationException($"index.html has {part.Count(html)} matches for {part}, not one.");

    [GeneratedRegex("""\s*<title>[^<]*</title>""")]
    private static partial Regex Title();

    [GeneratedRegex("""<meta name="description" content="[^"]*" />""")]
    private static partial Regex Description();

    [GeneratedRegex("</head>")]
    private static partial Regex HeadEnd();

    [GeneratedRegex("<div id=\"app\">.*?</div>\\s*<div id=\"blazor-error-ui\"", RegexOptions.Singleline)]
    private static partial Regex AppContent();
}
