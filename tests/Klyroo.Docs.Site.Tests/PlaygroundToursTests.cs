using System.Text.RegularExpressions;
using Klyroo.Docs.Site.Library;
using Klyroo.Playground.Shell;

namespace Klyroo.Docs.Site.Tests;

/// <summary>
/// The features the playground explains (<c>Tours.cs</c>, compiled into this project) against the pages that show them and the documentation they send to: a renamed knob, guide
/// or type would leave a feature that sets nothing up, or a link to the top of a page.
/// </summary>
public partial class PlaygroundToursTests
{
    private static readonly string? Workspace = FindWorkspace();

    public static TheoryData<string> Libraries => [.. Tours.All.Keys];

    [Theory]
    [MemberData(nameof(Libraries))]
    public void Every_feature_has_its_own_name_and_the_text_a_reader_needs(string library)
    {
        var tour = Tours.Of(library);
        Assert.Equal(tour.Shown.Count, tour.Shown.Select(f => f.Slug).Distinct().Count());
        Assert.Equal(tour.Shown.Count + tour.Further.Count, tour.Shown.Select(f => f.Title).Concat(tour.Further.Select(f => f.Title)).Distinct().Count());
        Assert.All(tour.Shown, f => Assert.All([f.Title, f.What, f.Try, f.Page], text => Assert.False(string.IsNullOrWhiteSpace(text), f.Slug)));
        Assert.All(tour.Shown, f => Assert.NotEmpty(f.ApiNames));
        Assert.All(tour.Further, f => Assert.All([f.Title, f.Text, f.Page], text => Assert.False(string.IsNullOrWhiteSpace(text), f.Title)));
    }

    [Theory]
    [MemberData(nameof(Libraries))]
    public void Every_knob_a_feature_sets_is_one_its_page_reads(string library)
    {
        if (Workspace is null) Assert.Skip("The tests do not run from a checkout.");
        var page = File.ReadAllText(PageOf(library));
        var knobs = KnobRead().Matches(page).SelectMany(m => Literal().Matches(m.Groups["key"].Value)).SelectMany(m => Numbered(m.Groups["text"].Value)).ToHashSet();
        Assert.All(Tours.Of(library).Shown.SelectMany(f => f.Preset.Select(p => (f.Slug, p.Key))), p => Assert.True(knobs.Contains(p.Key), $"{p.Slug} sets '{p.Key}', which the {library} page does not read."));
    }

    [Fact]
    public void Every_call_a_feature_of_the_agent_loads_is_one_of_the_examples()
    {
        if (Workspace is null) Assert.Skip("The tests do not run from a checkout.");
        var page = File.ReadAllText(PageOf("agent"));
        Assert.All(Tours.Of("agent").Shown.SelectMany(f => f.Preset).Where(p => p.Key == "call"), p => Assert.Contains($"new(\"{p.Value}\", ", page));
    }

    [Theory]
    [MemberData(nameof(Libraries))]
    public void Every_link_goes_to_a_section_that_exists_and_every_type_is_in_the_api_reference(string library)
    {
        var repo = Workspace is null ? null : Path.Combine(Workspace, $"klyroo-{library}");
        if (!Directory.Exists(repo)) Assert.Skip("The library is not checked out beside this repository.");
        var site = LibraryDocs.Load(repo, $"klyroo-{library}", Library.Libraries.Load(Path.Combine(AppContext.BaseDirectory, "libraries.yml")));
        var tour = Tours.Of(library);
        foreach (var link in tour.Shown.Select(f => f.Page).Concat(tour.Further.Select(f => f.Page)))
        {
            var parts = link.Split('#');
            var page = site.Find(parts[0]);
            Assert.True(page is not null, $"{link}: the site of klyroo-{library} has no such page.");
            Assert.True(parts.Length == 1 || page.Headings.Any(h => h.Id == parts[1]), $"{link}: the page has no such section.");
        }
        var reference = File.ReadAllText(Path.Combine(repo, "docs", "api-reference.md"));
        Assert.All(tour.Shown.SelectMany(f => f.ApiNames).Distinct(), name => Assert.Matches($@"\b{Regex.Escape(name)}\b", reference));
    }

    private static string PageOf(string library) =>
        Directory.GetFiles(Path.Combine(Workspace!, "klyroo-stack", "playground", "Klyroo.Playground", "Pages"), "*Playground.razor")
            .Single(f => Path.GetFileName(f).Equals($"{library}Playground.razor", StringComparison.OrdinalIgnoreCase));

    // The query page reads the knobs of its three rules in a loop: r{n}on stands for r1on, r2on and r3on.
    private static IEnumerable<string> Numbered(string key) => key.Contains("{n}") ? Enumerable.Range(1, 3).Select(n => key.Replace("{n}", $"{n}")) : [key];

    // The folder that holds the repositories side by side.
    private static string? FindWorkspace()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "klyroo-stack", "playground"))) return dir.FullName;
        }
        return null;
    }

    [GeneratedRegex(@"\bK\.(Str|Bool|Int|Enum)\((?<key>[^,]+),")]
    private static partial Regex KnobRead();

    [GeneratedRegex("\"(?<text>[^\"]+)\"")]
    private static partial Regex Literal();
}
