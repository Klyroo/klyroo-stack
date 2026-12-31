using System.Reflection;
using System.Text;
using Klyroo.Guides;
using Klyroo.Playground;
using Klyroo.Playground.Data;
using Klyroo.Playground.Prerender;
using Klyroo.Playground.Shell;
using Klyroo.Stack;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

// usage: Klyroo.Playground.Prerender <published-folder> [base-path]
// Fills index.html of the published playground with the HTML of its home page, and writes one <route>/index.html per page with the HTML of that page.
if (args.Length is 0 or > 2)
{
    Console.Error.WriteLine("usage: Klyroo.Playground.Prerender <published-folder> [base-path]");
    return 2;
}
var folder = Path.GetFullPath(args[0]);
var basePath = args.Length == 2 ? args[1] : "/playground/";
var baseUri = new Uri(new Uri("https://klyroo.xyz"), basePath).AbsoluteUri;
var shell = await File.ReadAllTextAsync(Path.Combine(folder, "index.html"));

// Every page of the app without a parameter in its address. The home page is the one with an empty route.
var routes = typeof(App).Assembly.GetTypes()
    .SelectMany(t => t.GetCustomAttributes<RouteAttribute>())
    .Select(r => r.Template.Trim('/'))
    .Where(r => !r.Contains('{'))
    .Order(StringComparer.Ordinal)
    .ToList();

foreach (var route in routes)
{
    var html = Page.Fill(shell, await RenderAsync(route), Libraries.Find(route)?.Summary);
    var file = Path.Combine(folder, route, "index.html");
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    await File.WriteAllTextAsync(file, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    Console.WriteLine($"{(route.Length == 0 ? "home" : route)}: {html.Length / 1024} KB");
}
return 0;

async Task<(string Head, string Body)> RenderAsync(string route)
{
    // The builder of a web app for the services Razor components expect of their host; the app is never started.
    var builder = WebApplication.CreateSlimBuilder();
    builder.Logging.SetMinimumLevel(LogLevel.Error);
    var services = builder.Services;
    // The services a component finds in a static render (no JavaScript, no form post), then what Program.cs of the playground adds.
    services.AddRazorComponents();
    services.AddKlyrooStack();
    services.AddKlyrooGuides(guides =>
    {
        foreach (var guide in SampleGuides.All) guides.Add(guide);
    });
    services.AddTeamDb();
    services.AddScoped<Knobs>();
    services.Replace(ServiceDescriptor.Scoped<NavigationManager>(_ => new FixedNavigation(baseUri, baseUri + (route.Length == 0 ? "" : route + "/"))));
    services.AddScoped(_ => new HttpClient(new PublishedFiles(folder, baseUri)) { BaseAddress = new Uri(baseUri) });

    await using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    await using var renderer = new HtmlRenderer(scope.ServiceProvider, host.Services.GetRequiredService<ILoggerFactory>());
    return await renderer.Dispatcher.InvokeAsync(async () =>
    {
        // The head outlet first: the title and the styles of the page find it when the page renders.
        var head = await renderer.RenderComponentAsync<HeadOutlet>();
        var body = await renderer.RenderComponentAsync<App>();
        var boot = await renderer.RenderComponentAsync<Boot>();
        return (head.ToHtmlString(), boot.ToHtmlString() + body.ToHtmlString());
    });
}
