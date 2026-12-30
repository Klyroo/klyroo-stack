namespace Klyroo.Playground.Shell;

/// <summary>
/// One feature of a library that its playground shows: what it does, what to try, the types behind it, the guide that explains it, and the knobs that set it up.
/// Choosing it opens <see cref="Href"/>, so a feature is an address that can be shared, opened in a tab and left with Back.
/// </summary>
/// <param name="Slug">The name of the feature in the address (<c>?k.show=tree</c>).</param>
/// <param name="Title">Two or three words for the list of features.</param>
/// <param name="What">What the feature does and why an app needs it.</param>
/// <param name="Try">What to do on the page, and what to look at.</param>
/// <param name="Api">The types and parameters to look up, separated by commas.</param>
/// <param name="Page">The page of the documentation site of the library, with the anchor of the section.</param>
/// <param name="Set">The knobs that set the feature up, written as a query (<c>tree=1&amp;size=10</c>). The knobs left out go back to their default.</param>
public sealed record Feature(string Slug, string Title, string What, string Try, string Api, string Page, string Set = "")
{
    /// <summary>The knob that names the feature on show. It is not a parameter of a component, so the pages never read it.</summary>
    public const string Knob = "show";

    /// <summary>
    /// The knobs that choose what a page shows (its component, its form, its target). When one of them no longer has the value of the feature, the page is about something
    /// else and the text of the feature is no longer true.
    /// </summary>
    private static readonly string[] Subjects = ["component", "tpl", "target"];

    public IReadOnlyList<string> ApiNames { get; } = Api.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The knobs of <see cref="Set"/>, by key.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Preset { get; } =
        [.. Set.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Select(p => KeyValuePair.Create(p[0], p[1]))];

    /// <summary>The address of the feature, relative to the base of the playground.</summary>
    public string Href(string library) =>
        $"{library}/?{Knobs.Prefix}{Knob}={Slug}" + string.Concat(Preset.Select(p => $"&{Knobs.Prefix}{p.Key}={Uri.EscapeDataString(p.Value)}"));

    /// <summary>Whether the page still shows what the feature is about, whatever the other knobs became.</summary>
    public bool IsAbout(Knobs knobs) => Preset.All(p => !Subjects.Contains(p.Key) || knobs.Get(p.Key) == p.Value);

    /// <summary>Whether every knob of the feature still has its value.</summary>
    public bool IsSetUp(Knobs knobs) => Preset.All(p => knobs.Get(p.Key) == p.Value);
}

/// <summary>A feature the playground does not run (it needs a server, a database or a bigger page), with the page of the documentation that shows it.</summary>
public sealed record FurtherFeature(string Title, string Text, string Page);
