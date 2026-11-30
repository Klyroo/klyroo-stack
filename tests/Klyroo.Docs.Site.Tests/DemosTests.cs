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

        Assert.Equal([("<p>a</p>", "demo", "One"), ("<p>b</p>", "demo", "Two"), ("<p>c</p>", null, null)], parts);
    }

    [Fact]
    public void The_hub_examples_are_found_by_name_and_an_unknown_name_is_not()
    {
        Assert.NotNull(Demos.Find("ButtonVariantsExample"));
        Assert.Null(Demos.Find("NoSuchExample"));
    }

    [Fact]
    public void A_fence_that_names_an_icon_set_is_replaced_by_its_marker()
    {
        var html = new MarkdownRenderer().Render("```text icons=\"icons/lucide.json\"\nThe gallery.\n```\n", "", "./").Html;

        Assert.Equal("<!--icons:icons/lucide.json-->", html.Trim());
        Assert.Equal(["icons/lucide.json"], Demos.IconFiles(html));
        Assert.Equal(("icons", "icons/lucide.json"), (Demos.Split(html)[0].Kind, Demos.Split(html)[0].Argument));
    }

    [Fact]
    public void An_icon_set_is_read_from_its_json_file_and_a_bad_one_names_the_file()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var good = Path.Combine(folder, "set.json");
            File.WriteAllText(good, """{"name":"Lucide","prefix":"lucide","license":"ISC","licenseUrl":"https://example.test","size":24,"icons":[{"n":"check","b":"<path d=\"m5 12 5 5L20 7\"/>","a":["tick"],"x":true},{"n":"x","b":"<path d=\"M18 6 6 18\"/>"}]}""");
            var set = IconSet.Load(good, "docs/set.json");

            Assert.Equal(["check", "x"], set.Icons.Select(i => i.Name));
            Assert.True(set.Icons[0].Builtin);
            Assert.False(set.Icons[1].Builtin);
            Assert.Equal(["tick"], set.Icons[0].Aliases);

            var bad = Path.Combine(folder, "bad.json");
            File.WriteAllText(bad, """{"name":"Lucide","prefix":"","license":"ISC","licenseUrl":"","size":24,"icons":[]}""");
            Assert.Contains("docs/bad.json", Assert.Throws<ContentException>(() => IconSet.Load(bad, "docs/bad.json")).Message);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
