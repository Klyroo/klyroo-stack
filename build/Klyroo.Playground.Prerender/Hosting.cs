using System.Net;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Playground.Prerender;

/// <summary>The address of the page being drawn. Nothing navigates while a page is written.</summary>
internal sealed class FixedNavigation : NavigationManager
{
    public FixedNavigation(string baseUri, string uri) => Initialize(baseUri, uri);

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
    }
}

/// <summary>Answers the requests of a page (the sample files) from the published folder.</summary>
internal sealed class PublishedFiles(string folder, string baseUri) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri!.AbsoluteUri;
        var file = address.StartsWith(baseUri, StringComparison.Ordinal) ? Path.GetFullPath(Path.Combine(folder, Uri.UnescapeDataString(address[baseUri.Length..]))) : "";
        var found = file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(file);
        return Task.FromResult(found
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(File.ReadAllBytes(file)), RequestMessage = request }
            : new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
    }
}
