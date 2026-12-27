using System.Text.RegularExpressions;

namespace Klyroo.Stack.E2E;

/// <summary>
/// KlyFormEngine of Klyroo.Form posted from static server rendering (<c>FormName</c>) on <c>/ssr/components/form-engine</c>: the post is validated on the
/// server and rendered again with its errors, a valid post saves and redirects (post, redirect, get), numbers are read in the culture of the request,
/// <c>Enhance</c> updates the page in place, and <c>CascadeEditContext</c> shows the errors in a <c>ValidationMessage</c>. Static by nature: no render mode
/// theory. Run in Chromium and Firefox (KLYROO_BROWSER=firefox).
/// </summary>
public class FormStaticPostTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Order => Page.GetByTestId("form-static-post");
    private ILocator Subscription => Page.GetByTestId("form-enhanced-post");
    private ILocator Shipment => Page.GetByTestId("form-edit-context");

    // The label of a required field ends with an aria-hidden asterisk, so the input is found by the key of its field. The key is also the label here.
    private static ILocator Field(ILocator form, string key) => form.Locator($"[data-form-field='{key}'] input:not([type=hidden])");

    /// <summary>
    /// Types text into a number field as it is posted. The field is an input of type number, which a browser posts in the invariant form and where it
    /// does not let anyone type a group separator, so the input becomes a text input first: what a browser without number inputs, or a custom
    /// control, posts. The server must read it in the culture of the request.
    /// </summary>
    private static async Task FillAsText(ILocator input, string text)
    {
        await input.EvaluateAsync("e => { e.type = 'text'; }");
        await input.FillAsync(text);
    }

    private static ILocator Error(ILocator form, string key) => form.Locator($"[data-form-field='{key}'] [data-slot=form-field-error]");

    /// <summary>Clicks a button that posts the whole page (no enhanced navigation) and returns the response the page ends on, after any redirect.</summary>
    private static async Task<IResponse> PostAndLoad(IPage page, ILocator button)
    {
        // The document response of the main frame that is not a redirect: the page itself after an invalid post, the GET after a valid one.
        var response = await page.RunAndWaitForResponseAsync(
            () => button.ClickAsync(),
            r => r.Request.IsNavigationRequest && r.Frame == page.MainFrame && r.Status is < 300 or >= 400);
        await page.WaitForURLAsync(response.Url, new() { WaitUntil = WaitUntilState.Load });
        await page.WaitForFunctionAsync("() => !!customElements.get('kly-popover')");
        return response;
    }

    [Fact]
    public async Task Named_form_renders_to_post_with_an_antiforgery_token_and_no_violations()
    {
        await Open("ssr", "form-engine");

        var form = Order.Locator("form");
        await Assertions.Expect(form).ToHaveAttributeAsync("method", "post");
        await Assertions.Expect(form.Locator("input[name=_handler]")).ToHaveValueAsync("static-order");
        await Assertions.Expect(form.Locator("input[name=__RequestVerificationToken]")).ToHaveCountAsync(1);
        await Assertions.Expect(Field(Order, "Customer")).ToHaveAttributeAsync("name", "kf[Customer]");
        await Assertions.Expect(Field(Order, "Customer")).ToHaveAccessibleNameAsync("Customer");
        await AssertNoAccessibilityViolations();
    }

    [Fact]
    public async Task Invalid_post_renders_the_form_again_with_its_errors_and_the_summary()
    {
        await Open("ssr", "form-engine");
        await Field(Order, "Customer").FillAsync("Ada");

        var response = await PostAndLoad(Page, Order.GetByRole(AriaRole.Button, new() { Name = "Place order" }));

        // No redirect: the page answers the post itself, with the form and its errors.
        Assert.Equal("POST", response.Request.Method);
        Assert.Equal(200, response.Status);
        Assert.EndsWith("/ssr/components/form-engine", new Uri(Page.Url).AbsolutePath);
        await Assertions.Expect(Error(Order, "Amount")).ToBeVisibleAsync();
        await Assertions.Expect(Error(Order, "Customer")).ToHaveCountAsync(0);
        // What the user typed is still there.
        await Assertions.Expect(Field(Order, "Customer")).ToHaveValueAsync("Ada");
        // The summary lists the error and, without script, links to the field.
        var summary = Order.Locator("[data-slot=form-error-summary]");
        await Assertions.Expect(summary).ToBeVisibleAsync();
        var link = summary.Locator("a[data-slot=form-error-summary-link]");
        await Assertions.Expect(link).ToHaveCountAsync(1);
        var target = (await link.GetAttributeAsync("href"))!;
        Assert.StartsWith("#", target);
        Assert.Equal(1, await Page.Locator(target).CountAsync());
        Assert.Equal(0, await Page.GetByTestId("form-static-post-saved").CountAsync());
        await AssertNoAccessibilityViolations();
    }

    [Fact]
    public async Task Valid_post_saves_then_redirects_so_a_reload_does_not_post_again()
    {
        await Open("ssr", "form-engine");
        await Field(Order, "Customer").FillAsync("Grace");
        await Field(Order, "Amount").FillAsync("12.5");

        var response = await PostAndLoad(Page, Order.GetByRole(AriaRole.Button, new() { Name = "Place order" }));

        // Post, redirect, get.
        Assert.Equal("GET", response.Request.Method);
        Assert.Equal("POST", response.Request.RedirectedFrom?.Method);
        Assert.Equal("?customer=Grace&amount=12.5", new Uri(Page.Url).Query);
        await Assertions.Expect(Page.GetByTestId("form-static-post-saved")).ToHaveTextAsync("Saved the order of Grace for 12.5.");

        var reload = await Page.ReloadAsync();

        Assert.Equal("GET", reload!.Request.Method);
        Assert.Null(reload.Request.RedirectedFrom);
        await Assertions.Expect(Page.GetByTestId("form-static-post-saved")).ToHaveTextAsync("Saved the order of Grace for 12.5.");
    }

    [Fact]
    public async Task French_request_reads_a_number_written_with_a_space_and_a_comma()
    {
        var page = await NewPage("fr-FR,fr;q=0.9", "fr-FR");
        await page.GotoAsync("/ssr/components/form-engine");
        await page.WaitForFunctionAsync("() => !!customElements.get('kly-popover')");
        var order = page.GetByTestId("form-static-post");
        await Field(order, "Customer").FillAsync("Zoé");
        await FillAsText(Field(order, "Amount"), "1 234,5");

        await PostAndLoad(page, order.GetByRole(AriaRole.Button, new() { Name = "Place order" }));

        Assert.Equal("?customer=Zo%C3%A9&amount=1234.5", new Uri(page.Url).Query);
        await Assertions.Expect(page.GetByTestId("form-static-post-saved")).ToHaveTextAsync("Saved the order of Zoé for 1234.5.");
    }

    [Fact]
    public async Task English_request_refuses_a_comma_in_place_of_the_decimal_point()
    {
        await Open("ssr", "form-engine");
        await Field(Order, "Customer").FillAsync("Ada");
        await FillAsText(Field(Order, "Amount"), "1,5");

        await PostAndLoad(Page, Order.GetByRole(AriaRole.Button, new() { Name = "Place order" }));

        // Never read as 15: an error, and the server renders the text back into the field. The field is a number input again, and a browser shows
        // a value that is no number as an empty field, so the text is in the value attribute only.
        await Assertions.Expect(Error(Order, "Amount")).ToBeVisibleAsync();
        await Assertions.Expect(Field(Order, "Amount")).ToHaveAttributeAsync("value", "1,5");
        Assert.Equal("", new Uri(Page.Url).Query);
    }

    /// <summary>
    /// Waits for the text of an element with short evaluations. In Firefox, a Playwright assertion that polls in the page while an enhanced post is
    /// merged into the document keeps the update from showing, or crashes the tab: the page then logs that the execution of its microtasks was
    /// reordered. Reading the document now and then does not interfere.
    /// </summary>
    private async Task WaitForText(string selector, string expected)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        string? text = null;
        while (DateTime.UtcNow < deadline)
        {
            text = await Page.EvaluateAsync<string?>("s => document.querySelector(s)?.textContent?.trim() ?? null", selector);
            if (text == expected) return;
            await Page.WaitForTimeoutAsync(100);
        }
        Assert.Fail($"{selector} shows \"{text}\", not \"{expected}\"");
    }

    [Fact]
    public async Task Enhanced_post_updates_the_page_in_place_without_loading_it_again()
    {
        await Open("ssr", "form-engine");
        await Assertions.Expect(Subscription.Locator("form")).ToHaveAttributeAsync("data-enhance", new Regex(".*"));
        // A full load would drop this.
        await Page.EvaluateAsync("() => { window.__notReloaded = true; }");
        var loads = 0;
        Page.Load += (_, _) => loads++;

        await Field(Subscription, "Email").FillAsync("not an address");
        await Subscription.GetByRole(AriaRole.Button, new() { Name = "Subscribe" }).ClickAsync();

        await WaitForText("[data-testid=form-enhanced-post] [data-form-field=Email] [data-slot=form-field-error]", "Enter a valid email address");
        Assert.True(await Page.EvaluateAsync<bool>("() => window.__notReloaded === true"), "an enhanced post must not load the page again");

        await Field(Subscription, "Email").FillAsync("ada@example.com");
        await Subscription.GetByRole(AriaRole.Button, new() { Name = "Subscribe" }).ClickAsync();

        await WaitForText("[data-testid=form-enhanced-post-done]", "Subscribed ada@example.com.");
        await Assertions.Expect(Error(Subscription, "Email")).ToHaveCountAsync(0);
        Assert.True(await Page.EvaluateAsync<bool>("() => window.__notReloaded === true"), "an enhanced post must not load the page again");
        Assert.Equal(0, loads);
        await AssertNoAccessibilityViolations();
    }

    [Fact]
    public async Task ValidationMessage_of_a_cascaded_EditContext_shows_the_error_of_the_engine()
    {
        await Open("ssr", "form-engine");
        var message = Page.GetByTestId("form-edit-context-message");
        await Assertions.Expect(message).ToBeEmptyAsync();

        await PostAndLoad(Page, Shipment.GetByRole(AriaRole.Button, new() { Name = "Ship" }));

        var error = Error(Shipment, "City");
        await Assertions.Expect(error).ToBeVisibleAsync();
        var text = (await error.InnerTextAsync()).Trim();
        Assert.False(string.IsNullOrEmpty(text));
        await Assertions.Expect(message.Locator(".validation-message")).ToHaveTextAsync(text);
    }
}
