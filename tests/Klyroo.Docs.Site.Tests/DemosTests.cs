using Klyroo.Docs.Site.Content;

namespace Klyroo.Docs.Site.Tests;

public class DemosTests
{
    [Fact]
    public void A_fence_that_names_an_example_gets_a_marker_before_its_block()
    {
        var html = new MarkdownRenderer().Render("```razor demo=\"ButtonVariantsExample\"\n<KlyButton />\n```\n", "", "./").Html;

        Assert.StartsWith("<!--demo:ButtonVariantsExample-->", html.TrimStart());
        Assert.Equal(["ButtonVariantsExample"], Demos.Names(html));
    }

    [Fact]
    public void A_plain_fence_has_no_marker()
    {
        Assert.Empty(Demos.Names(new MarkdownRenderer().Render("```razor\n<KlyButton />\n```\n", "", "./").Html));
    }

    [Fact]
    public void A_body_is_cut_at_its_markers()
    {
        var parts = Demos.Split("<p>a</p><!--demo:One--><p>b</p><!--demo:Two--><p>c</p>");

        Assert.Equal([("<p>a</p>", "One"), ("<p>b</p>", "Two"), ("<p>c</p>", null)], parts);
    }

    [Fact]
    public void The_hub_examples_are_found_by_name_and_an_unknown_name_is_not()
    {
        Assert.NotNull(Demos.Find("ButtonVariantsExample"));
        Assert.Null(Demos.Find("NoSuchExample"));
    }
}
