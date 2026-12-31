using Klyroo.Agent.Chat;
using Klyroo.DB;
using Klyroo.Form;
using Klyroo.Guides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace KlyrooAdminApp.Services;

/// <summary>Registers the services of the app. The server and, when there is one, the WebAssembly client call it, so both register the same services.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddKlyrooAgentChat();
        // The forms of the app save something: their button says so.
        services.AddKlyrooForm(form => form.Texts("en", texts => texts with { Submit = "Save" }));
        services.AddKlyrooGuides(guides =>
        {
            foreach (var guide in AppGuides.All) guides.Add(guide);
        });

        // One API and one database per browser tab in WebAssembly, or per circuit on the server.
        services.AddScoped(provider => new SampleApi(Storage(provider, "api")));
        services.AddScoped(provider => new BackOfficeDb(new LiveDbOptions { Storage = Storage(provider, "app") }, provider.GetRequiredService<SampleApi>()));
        return services;
    }

    /// <summary>
    /// The rows are kept in the IndexedDB of the browser when the app runs in it: they are there after a reload and with no network. On the server they are in
    /// memory, because a server has no browser to write to: they last as long as the circuit.
    /// </summary>
    private static ILiveStorage Storage(IServiceProvider provider, string name) => OperatingSystem.IsBrowser()
        ? new BrowserLiveStorage(provider.GetRequiredService<IJSRuntime>(), "KlyrooAdminApp-" + name)
        : new MemoryLiveStorage();
}
