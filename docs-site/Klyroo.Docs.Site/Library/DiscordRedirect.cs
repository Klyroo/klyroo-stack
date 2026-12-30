using System.Net;

namespace Klyroo.Docs.Site.Library;

/// <summary>
/// The page <c>discord/</c> of the klyroo-stack site, which sends the reader to the current invite of the Discord server. A static host has no redirects, so it is a
/// small HTML page with a <c>refresh</c>, and a link for a browser that does not follow it.
/// </summary>
public static class DiscordRedirect
{
    /// <summary>The address of the page below the site, with a trailing slash like every page.</summary>
    public const string Route = "discord/";

    public static string Html(string invite)
    {
        var url = WebUtility.HtmlEncode(invite);
        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                <meta name="robots" content="noindex" />
                <meta http-equiv="refresh" content="0; url={url}" />
                <title>Klyroo on Discord</title>
            </head>
            <body>
                <h1>Klyroo on Discord</h1>
                <p><a href="{url}">Join the Klyroo server on Discord</a></p>
            </body>
            </html>
            """;
    }
}
