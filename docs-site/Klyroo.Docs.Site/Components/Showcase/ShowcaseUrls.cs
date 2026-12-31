using Klyroo.Docs.Site.Content;
using Klyroo.Docs.Site.Library;

namespace Klyroo.Docs.Site.Components.Showcase;

/// <summary>Where the buttons of the showcase lead: the docs of each library, its playground, and the organisation.</summary>
public sealed class ShowcaseUrls(Libraries libraries, SiteSettings settings)
{
    /// <summary>The site of the library (<c>https://table.klyroo.xyz/</c>).</summary>
    public string Docs(MetroLine line) => libraries.SiteUrl(line.Repo);

    /// <summary>The WebAssembly playground of the library, below this site (<c>https://klyroo.xyz/playground/table/</c>), or null when the library has none.</summary>
    public string? Playground(MetroLine line) => libraries.PlaygroundOf(line.Repo) is not null ? Playground() + line.Key + "/" : null;

    public string Playground() => libraries.PlaygroundUrl ?? libraries.SiteUrl(settings.RepoName) + "playground/";

    /// <summary>The live demo of the klyroo-admin template, a WebAssembly app below the site of the stack.</summary>
    public string Demo() => libraries.SiteUrl(settings.RepoName) + "demo/";

    public string Organization => $"https://github.com/{libraries.Organization}";

    public string Repository => settings.GithubUrl;

    public string NuGet(string package) => "https://www.nuget.org/packages/" + Uri.EscapeDataString(package);
}
