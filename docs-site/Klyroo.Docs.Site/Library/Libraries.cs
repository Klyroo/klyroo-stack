using Klyroo.Docs.Site.Content;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Klyroo.Docs.Site.Library;

/// <summary>A Klyroo library that has a documentation site, with the accent color that makes its site recognizable among the others.</summary>
public sealed record LibraryInfo(string Repo, string Name, string? Accent = null, string? Playground = null, string? Mark = null)
{
    /// <summary>The name that follows <c>klyroo/</c> in the wordmark: <c>table</c> for <c>klyroo-table</c>.</summary>
    public string ShortName => Repo.StartsWith("klyroo-", StringComparison.OrdinalIgnoreCase) ? Repo["klyroo-".Length..] : Repo;
}

/// <summary>The Klyroo libraries listed in the header of every site (<c>libraries.yml</c>), and where their sites are.</summary>
public sealed class Libraries
{
    public required string Organization { get; init; }

    /// <summary>The custom root domain (e.g. <c>klyroo.xyz</c>), when set. <c>klyroo-stack</c> lives at the root and every other <c>klyroo-&lt;short&gt;</c> at <c>&lt;short&gt;.&lt;domain&gt;</c>.</summary>
    public string? Domain { get; init; }

    /// <summary>The fallback GitHub Pages host (<c>https://klyroo.github.io</c>), without a trailing slash, used when <see cref="Domain"/> is unset.</summary>
    public required string PagesUrl { get; init; }

    /// <summary>The address of the playground app (<c>https://klyroo.xyz/playground/</c>), with a trailing slash. Null when there is none.</summary>
    public string? PlaygroundUrl { get; init; }

    /// <summary>The invite of the Discord server (<c>https://discord.gg/...</c>), or null when there is no server. Links use <see cref="DiscordUrl"/>, which outlives an invite.</summary>
    public string? DiscordInvite { get; init; }

    /// <summary>The address every link to the Discord server has (<c>https://klyroo.xyz/discord/</c>): the page of the klyroo-stack site that redirects to <see cref="DiscordInvite"/>. Null when there is no server.</summary>
    public string? DiscordUrl => DiscordInvite is null ? null : SiteUrl(HubRepo) + DiscordRedirect.Route;

    /// <summary>The repository of the hub, whose site is at the root of <see cref="Domain"/>.</summary>
    public const string HubRepo = "klyroo-stack";

    public required IReadOnlyList<LibraryInfo> Items { get; init; }

    /// <summary>The address of the playground of a library (<c>.../playground/table/</c>), or null when the library has none or no playground is configured.</summary>
    public string? PlaygroundOf(string repo) => PlaygroundUrl is not null && Find(repo)?.Playground is { Length: > 0 } slug ? $"{PlaygroundUrl}{slug}/" : null;

    public LibraryInfo? Find(string repo) => Items.FirstOrDefault(l => l.Repo.Equals(repo, StringComparison.OrdinalIgnoreCase));

    /// <summary>The custom domain hostname for a repository (<c>klyroo.xyz</c> or <c>table.klyroo.xyz</c>), or null when <see cref="Domain"/> is unset.</summary>
    public string? CustomDomain(string repo)
    {
        if (Domain is not { Length: > 0 } domain)
        {
            return null;
        }
        if (repo.Equals(HubRepo, StringComparison.OrdinalIgnoreCase))
        {
            return domain;
        }
        var shortName = repo.StartsWith("klyroo-", StringComparison.OrdinalIgnoreCase) ? repo["klyroo-".Length..] : repo;
        return $"{shortName}.{domain}";
    }

    /// <summary>The address of the site of a library, with a trailing slash.</summary>
    public string SiteUrl(string repo) => CustomDomain(repo) is { } host ? $"https://{host}/" : $"{PagesUrl}/{repo}/";

    public string GithubUrl(string repo) => $"https://github.com/{Organization}/{repo}";

    /// <summary>The social preview image of a library, hosted in its repository's <c>.github/assets/playground-light.png</c>.</summary>
    public string SocialImageUrl(string repo, string branch = "main") =>
        $"https://raw.githubusercontent.com/{Organization}/{repo}/{branch}/.github/assets/playground-light.png";

    public static Libraries Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new ContentException($"{path}: the list of the Klyroo libraries is missing.");
        }
        var file = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).IgnoreUnmatchedProperties().Build().Deserialize<LibrariesFile>(File.ReadAllText(path));
        return new Libraries
        {
            Organization = file.Organization ?? "klyroo",
            Domain = file.Domain is { Length: > 0 } domain ? domain.Trim().TrimEnd('/') : null,
            PagesUrl = (file.Pages ?? "https://klyroo.github.io").TrimEnd('/'),
            PlaygroundUrl = file.Playground is { Length: > 0 } playground ? playground.TrimEnd('/') + "/" : null,
            DiscordInvite = file.Discord is not { Length: > 0 } discord ? null
                : Uri.TryCreate(discord, UriKind.Absolute, out var invite) && invite.Scheme == Uri.UriSchemeHttps ? invite.AbsoluteUri
                : throw new ContentException($"{path}: discord is '{discord}', which is not an https address."),
            Items = [.. (file.Libraries ?? []).Select(l => new LibraryInfo(l.Repo ?? throw new ContentException($"{path}: a library has no repo."), l.Name ?? l.Repo, l.Accent, l.Playground, l.Mark))],
        };
    }

    private sealed class LibrariesFile
    {
        public string? Organization { get; set; }
        public string? Domain { get; set; }
        public string? Pages { get; set; }
        public string? Playground { get; set; }
        public string? Discord { get; set; }
        public List<LibraryEntry>? Libraries { get; set; }
    }

    private sealed class LibraryEntry
    {
        public string? Repo { get; set; }
        public string? Name { get; set; }
        public string? Accent { get; set; }
        public string? Playground { get; set; }
        public string? Mark { get; set; }
    }
}
