using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.Stack.Site.Client.Docs;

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

    [GeneratedRegex(@"<!--(?<kind>demo|icons):(?<arg>[A-Za-z0-9_./-]+)-->")]
    private static partial Regex InHtml();

    /// <summary>The marker for the example named in an info string, or null when it names none.</summary>
    public static string? Marker(string info) => InInfo().Match(info) is { Success: true } m ? $"<!--demo:{m.Groups["name"].Value}-->" : null;

    /// <summary>The marker of the icon gallery a fence asks for (<c>icons="icons/lucide.json"</c>, a file below <c>docs/</c>), or null when it asks for none.</summary>
    public static string? IconsMarker(string info) => IconsInInfo().Match(info) is { Success: true } m ? $"<!--icons:{m.Groups["path"].Value}-->" : null;

    /// <summary>The component of an example, or null when the hub site has none of that name.</summary>
    public static Type? Find(string name) => ExamplesAssembly.GetType($"Klyroo.Stack.Site.Client.Examples.{name}");

    /// <summary>The names of the examples a rendered body asks for.</summary>
    public static IEnumerable<string> Names(string html) => InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "demo").Select(m => m.Groups["arg"].Value);

    /// <summary>The icon files a rendered body asks for, as written in the fence.</summary>
    public static IEnumerable<string> IconFiles(string html) => InHtml().Matches(html).Where(m => m.Groups["kind"].Value == "icons").Select(m => m.Groups["arg"].Value);

    /// <summary>A body cut at its markers: the HTML between them, and what is asked for after each piece (<c>demo</c> with an example name, <c>icons</c> with a file; null after the last).</summary>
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
