using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.Stack.Site.Client.Docs;
using Klyroo.Stack.Site.Client.Examples.Plots;

namespace Klyroo.Docs.Site.Content;

/// <summary>
/// The live examples of the component pages. A fenced block whose info string says <c>demo="ButtonVariantsExample"</c> is the source of a Razor component of the hub
/// site (<c>site/Klyroo.Stack.Site.Client/Examples</c>); the Markdown renderer writes a marker before the block and the page draws the component in that place.
/// On GitHub the same block is a plain Razor snippet, since the rest of the info string is ignored.
/// </summary>
public static partial class Demos
{
    private static readonly Assembly ExamplesAssembly = typeof(Catalog).Assembly;

    [GeneratedRegex(@"demo=""(?<name>[A-Za-z0-9_]+)""")]
    private static partial Regex InInfo();

    [GeneratedRegex(@"icons=""(?<path>[A-Za-z0-9_./-]+)""")]
    private static partial Regex IconsInInfo();

    [GeneratedRegex(@"charts=""(?<family>[a-z-]+)""(?:\s+view=""(?<view>[a-z]+)"")?")]
    private static partial Regex ChartsInInfo();

    [GeneratedRegex(@"plot=""(?<name>[A-Za-z0-9_]+)""")]
    private static partial Regex PlotInInfo();

    [GeneratedRegex(@"<!--(?<kind>demo|icons|charts|plot):(?<arg>[A-Za-z0-9_./-]+)-->")]
    private static partial Regex InHtml();

    /// <summary>The marker for the example named in an info string, or null when it names none.</summary>
    public static string? Marker(string info) => InInfo().Match(info) is { Success: true } m ? $"<!--demo:{m.Groups["name"].Value}-->" : null;

    /// <summary>The marker of the icon gallery a fence asks for (<c>icons="icons/lucide.json"</c>, a file below <c>docs/</c>), or null when it asks for none.</summary>
    public static string? IconsMarker(string info) => IconsInInfo().Match(info) is { Success: true } m ? $"<!--icons:{m.Groups["path"].Value}-->" : null;

    /// <summary>What <c>charts="themes"</c> asks for: the bar that picks the theme of the charts of the page, instead of a family of them.</summary>
    public const string ChartThemeBar = "themes";

    /// <summary>The view of a family that only has the charts and their names, each a link to its code: <c>charts="lines" view="compact"</c>.</summary>
    public const string CompactView = "compact";

    /// <summary>The marker of the family of charts a fence asks for (<c>charts="lines"</c>, a name of <see cref="PlotCatalog"/>), or null when it asks for none.</summary>
    public static string? ChartsMarker(string info) =>
        ChartsInInfo().Match(info) is { Success: true } m ? $"<!--charts:{m.Groups["family"].Value}{(m.Groups["view"].Success ? "/" + m.Groups["view"].Value : "")}-->" : null;

    /// <summary>The marker of the chart to draw above the code of a fence (<c>plot="PlotLineMoving"</c>, a component of <see cref="PlotCatalog"/>), or null when it asks for none.</summary>
    public static string? PlotMarker(string info) => PlotInInfo().Match(info) is { Success: true } m ? $"<!--plot:{m.Groups["name"].Value}-->" : null;

    /// <summary>The family and the view a marker asks for; the view is null for the cards with their code.</summary>
    public static (string Family, string? View) Charts(string argument) => argument.Split('/', 2) is [var family, var view] ? (family, view) : (argument, null);

    /// <summary>The families of charts a rendered body asks for, without the theme bar.</summary>
    public static IEnumerable<string> ChartFamilies(string html) =>
        InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "charts" && m.Groups["arg"].Value != ChartThemeBar).Select(m => Charts(m.Groups["arg"].Value).Family);

    /// <summary>What a rendered body asks of the chart gallery and the gallery does not have, as a sentence; null when it has everything.</summary>
    public static string? MissingChart(string html)
    {
        foreach (Match m in InHtml().Matches(html))
        {
            var argument = m.Groups["arg"].Value;
            if (m.Groups["kind"].Value == "plot" && PlotCatalog.Example(argument) is null)
            {
                return $"the block asks for the chart '{argument}', which is not in the gallery. Its charts are the components of site/Klyroo.Stack.Site.Client/Examples/Plots.";
            }
            if (m.Groups["kind"].Value != "charts" || argument == ChartThemeBar) continue;
            var (family, view) = Charts(argument);
            if (PlotCatalog.Find(family) is null)
            {
                return $"the block asks for the charts '{family}', which is not a family of the gallery. The families are: {string.Join(", ", PlotCatalog.All.Select(f => f.Id))}.";
            }
            if (view is not (null or CompactView)) return $"the block asks for the view '{view}' of the charts '{family}'. The only view with a name is '{CompactView}'.";
        }
        return null;
    }

    /// <summary>The headings of a page with the charts it draws, each under the heading of its family: the table of contents and the search then find a chart by its name.</summary>
    public static IReadOnlyList<MarkdownHeading> WithCharts(string html, IReadOnlyList<MarkdownHeading> headings)
    {
        var result = headings.ToList();
        foreach (Match m in InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "charts"))
        {
            // A compact view has links to the charts, whose anchors are in the page of the gallery.
            if (PlotCatalog.Find(m.Groups["arg"].Value) is not { } family) continue;
            // The heading the marker is under is the last one written before it.
            var index = result.FindLastIndex(h => html.IndexOf($"id=\"{h.Id}\"", StringComparison.Ordinal) is >= 0 and var at && at < m.Index);
            result.InsertRange(index + 1, family.Examples.Select(e => new MarkdownHeading(e.Id, e.Title, 3)));
        }
        return result;
    }

    /// <summary>The component of an example, or null when the hub site has none of that name.</summary>
    public static Type? Find(string name) => ExamplesAssembly.GetType($"Klyroo.Stack.Site.Client.Examples.{name}");

    /// <summary>The names of the examples a rendered body asks for.</summary>
    public static IEnumerable<string> Names(string html) => InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "demo").Select(m => m.Groups["arg"].Value);

    /// <summary>The icon files a rendered body asks for, as written in the fence.</summary>
    public static IEnumerable<string> IconFiles(string html) => InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "icons").Select(m => m.Groups["arg"].Value);

    /// <summary>A body cut at its markers: the HTML between them, and what is asked for after each piece (<c>demo</c> with an example name, <c>icons</c> with a file, <c>charts</c> with a family and its view, <c>plot</c> with a chart; null after the last).</summary>
    public static IReadOnlyList<(string Html, string? Kind, string? Argument)> Split(string html)
    {
        var parts = new List<(string, string?, string?)>();
        var last = 0;
        foreach (Match m in InHtml().Matches(html))
        {
            parts.Add((html[last..m.Index], m.Groups["kind"].Value, m.Groups["arg"].Value));
            last = m.Index + m.Length;
        }
        parts.Add((html[last..], null, null));
        return parts;
    }

    /// <summary>The message of a page that asks for an example the hub site does not have.</summary>
    public static string Missing(string page, string name) => $"{page}: the block asks for the example '{WebUtility.HtmlEncode(name)}', which the hub site does not have.";
}
