namespace Klyroo.Stack.Mcp.Tests;

public sealed class MarkdownSectionsTests
{
    private const string Guide = "# Theming\n\nIntro text.\n\n## Colors\n\nUse tokens.\n\n```md\n## Not a heading\n```\n\n## Dark mode\n\nToggle it.\n";

    [Fact]
    public void Filter_keeps_the_matching_sections_and_leaves_out_the_introduction()
    {
        var filtered = MarkdownSections.Filter(Guide, ["dark"]);

        Assert.Equal("## Dark mode\n\nToggle it.\n", filtered);
        Assert.DoesNotContain("Intro text", filtered);
    }

    [Fact]
    public void Filter_ignores_a_heading_inside_a_code_fence_and_returns_null_when_nothing_matches()
    {
        Assert.Null(MarkdownSections.Filter(Guide, ["not a heading"]));
        Assert.Contains("## Not a heading", MarkdownSections.Filter(Guide, ["colors"]));
    }
}
