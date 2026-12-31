using Klyroo.Agent.Chat;
using Klyroo.Guides;
using Klyroo.Stack;
using Klyroo.UI;
using Klyroo.UI.Images;

namespace Klyroo.Stack.Site.Client;

/// <summary>
/// Klyroo configuration shared by the server and the WebAssembly client, so components look the same
/// whichever runtime renders them.
/// </summary>
public static class PlaygroundServices
{
    public static IServiceCollection AddKlyrooSite(this IServiceCollection services)
    {
        services.AddKlyrooStack(configureUi: o =>
        {
            o.Images.AddLocal(ImageEndpoint, makeDefault: true);
        });
        // The guides that the checklist example lists, and the beacons of the beacon example. The other guides of the site are started from their component.
        services.AddKlyrooGuides(g =>
        {
            foreach (var guide in Examples.GuideDemo.All) g.Add(guide);
            g.AddBeacon(new("example-export") { Target = "beacon-export", Title = "New: export to Excel", Text = "The file keeps your filters." });
            g.AddBeacon(new("example-share") { Target = "beacon-share", Title = "Share a list", Text = "A link opens the list as you see it." });
        });
        // The streaming chat of the agent-chat page (an add-on: Klyroo.Stack does not register it). Its model is given by the example itself.
        services.AddKlyrooAgentChat();
        // A test hook of the data list examples: how many times the provider of a render was called.
        services.AddScoped<Examples.ProviderCallLog>();
        return services;
    }

    /// <summary>Where the server maps the image optimizer.</summary>
    public const string ImageEndpoint = KlyLocalImageProvider.DefaultEndpoint;

    /// <summary>Maps the first URL segment to a render mode; anything else renders statically.</summary>
    public static string? ModeFromPath(string path) =>
        path.TrimStart('/').Split('/', 2)[0] switch
        {
            "server" => "server",
            "wasm" => "wasm",
            "auto" => "auto",
            "ssr" => "ssr",
            _ => null,
        };

    public static readonly string[] Modes = ["ssr", "server", "wasm", "auto"];
}
