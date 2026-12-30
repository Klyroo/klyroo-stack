using Klyroo.Docs.Site.Content;
using Klyroo.Docs.Site.Library;

namespace Klyroo.Docs.Site.Tests;

public class DiscordTests
{
    private static Libraries Load(string yaml)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, yaml);
            return Libraries.Load(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Links_lead_to_the_page_of_the_hub_and_not_to_the_invite()
    {
        var libraries = Libraries.Load(Path.Combine(AppContext.BaseDirectory, "libraries.yml"));
        Assert.StartsWith("https://discord.gg/", libraries.DiscordInvite);
        Assert.Equal("https://klyroo.xyz/discord/", libraries.DiscordUrl);
    }

    [Fact]
    public void Without_an_invite_there_is_no_link() => Assert.Null(Load("domain: klyroo.xyz\n").DiscordUrl);

    [Fact]
    public void An_invite_that_is_not_an_https_address_is_an_error_that_names_it()
    {
        var error = Assert.Throws<ContentException>(() => Load("discord: discord.gg/abc\n"));
        Assert.Contains("'discord.gg/abc'", error.Message);
    }

    [Fact]
    public void The_page_redirects_to_the_invite_and_links_to_it()
    {
        var html = DiscordRedirect.Html("https://discord.gg/abc?a=1&b=2");
        Assert.Contains("""<meta http-equiv="refresh" content="0; url=https://discord.gg/abc?a=1&amp;b=2" />""", html);
        Assert.Contains("""<a href="https://discord.gg/abc?a=1&amp;b=2">""", html);
    }
}
