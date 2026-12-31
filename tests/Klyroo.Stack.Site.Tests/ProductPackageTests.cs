using Bunit;
using Klyroo.Stack.Site.Client;
using Klyroo.Stack.Site.Client.Docs;
using Klyroo.Stack.Site.Client.Pages;
using Klyroo.Stack.Site.Client.Pages.Stack;

namespace Klyroo.Stack.Site.Tests;

/// <summary>
/// The site must not tell visitors to install a package that is not published. Klyroo.UI.Tokens is independently packable. The build
/// tasks (Klyroo.UI.Build.Tasks, IsPackable false) ship inside the Klyroo.UI package.
/// </summary>
public sealed class ProductPackageTests : BunitContext
{
    public ProductPackageTests()
    {
        Services.AddKlyrooSite();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Renderer.SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("WebAssembly", isInteractive: true));
    }

    [Fact]
    public void No_library_names_the_build_tasks_as_its_core_package()
    {
        Assert.Equal("Klyroo.UI.Tokens", KlyrooStackProducts.Find("ui")!.CorePackage);
        Assert.DoesNotContain(KlyrooStackProducts.All, p => p.CorePackage?.Contains("Build.Tasks", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void The_Klyroo_UI_page_offers_the_component_and_token_packages()
    {
        var page = Render<KlyrooProductPage>(p => p.Add(x => x.Slug, "ui"));

        Assert.DoesNotContain("Build.Tasks", page.Markup);
        var commands = page.FindAll("[data-copy-text]").Select(b => b.GetAttribute("data-copy-text")).ToList();
        Assert.Contains("dotnet add package Klyroo.UI", commands);
        Assert.Contains("dotnet add package Klyroo.UI.Tokens", commands);
    }

    [Fact]
    public void A_library_with_a_headless_package_still_offers_both()
    {
        var page = Render<KlyrooProductPage>(p => p.Add(x => x.Slug, "query"));

        var commands = page.FindAll("[data-copy-text]").Select(b => b.GetAttribute("data-copy-text")).ToList();
        Assert.Contains("dotnet add package Klyroo.Query", commands);
        Assert.Contains("dotnet add package Klyroo.Query.Core", commands);
    }

    [Fact]
    public void The_home_page_lists_no_core_package_for_Klyroo_UI()
    {
        var home = Render<Home>();

        Assert.DoesNotContain("Build.Tasks", home.Markup);
    }
}
