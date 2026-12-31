using Klyroo.Stack;
using KlyrooAdminApp.Client;
using KlyrooAdminApp.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Demo>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The two calls of the Program.cs of the template.
builder.Services.AddKlyrooStack();
builder.Services.AddAppServices();

await builder.Build().RunAsync();
