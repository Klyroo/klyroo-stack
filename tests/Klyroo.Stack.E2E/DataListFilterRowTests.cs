namespace Klyroo.Stack.E2E;

/// <summary>
/// The filter row of a data list table (<c>FilterRow</c>) on <c>/components/data-list-editing</c>: a field per column under the header that sets the same rules as
/// the filter tags and the URL, and the "starts with" and "ends with" operators of a text filter, set from the tag of the filter or from the URL.
/// </summary>
public class DataListFilterRowTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private const string Slug = "data-list-editing";

    private ILocator List => Page.GetByTestId("list-filter-row");
    private ILocator FilterRow => List.Locator("thead tr[data-slot=filter-row]");
    private ILocator Rows => List.Locator("tbody tr[data-slot=row]");
    private ILocator NameField => FilterRow.GetByRole(AriaRole.Textbox, new() { Name = "Value for Name" });

    private Task<string[]> Names() => Rows.EvaluateAllAsync<string[]>("rows => rows.map(r => r.cells[0].textContent.trim())");

    private async Task ExpectNames(params string[] expected)
    {
        await Assertions.Expect(Rows).ToHaveCountAsync(expected.Length);
        Assert.Equal(expected, await Names());
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Typing_in_the_row_filters_the_list_and_the_URL_and_the_clear_button_removes_it(string mode)
    {
        await Open(mode, Slug);
        await Assertions.Expect(Rows).ToHaveCountAsync(10);
        // A field per filterable column, none for the email (FilterRow="false").
        await Assertions.Expect(FilterRow.Locator("[data-slot=filter-row-field]")).ToHaveCountAsync(4);
        await Assertions.Expect(FilterRow.Locator("th").Nth(1).Locator("[data-slot=filter-row-field]")).ToHaveCountAsync(0);

        await NameField.FillAsync("Café");
        await WaitForQuery("?row.f.name=Café");

        await ExpectNames("Café de la Gare", "Café des Arts", "Café Lumière", "Espresso Nord Café", "Grano Café", "La Tostadora Café");
        var tag = List.Locator("[data-slot=filter-tag]");
        await Assertions.Expect(tag).ToHaveCountAsync(1);
        await Assertions.Expect(tag.Locator("[data-slot=filter-tag-button]")).ToContainTextAsync("Café");

        await FilterRow.GetByRole(AriaRole.Button, new() { Name = "Remove filter Name" }).ClickAsync();
        await WaitForQuery("");
        await Assertions.Expect(Rows).ToHaveCountAsync(10);
        await Assertions.Expect(tag).ToHaveCountAsync(0);
        await Assertions.Expect(NameField).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Text_reported_while_a_changed_rule_is_on_its_way_to_the_browser_does_not_replace_the_rule()
    {
        // The rule has changed on the server and the browser has not drawn it yet when the pause of the typing ends.
        await DelayRenderBatches(Page, 600);
        await Open("server", Slug);
        await Assertions.Expect(Rows).ToHaveCountAsync(10);

        await TypeInOneTask(NameField, "zz", thenNavigateTo: "?row.f.name=Grano");

        await Assertions.Expect(NameField).ToHaveValueAsync("Grano", new() { Timeout = 15_000 });
        await Task.Delay(1_500, TestContext.Current.CancellationToken);
        await Assertions.Expect(NameField).ToHaveValueAsync("Grano");
        Assert.Equal("?row.f.name=Grano", Uri.UnescapeDataString(new Uri(Page.Url).Query));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Starts_with_and_ends_with_are_set_from_the_tag_and_shown_in_the_row(string mode)
    {
        await Open(mode, Slug);
        await NameField.FillAsync("Café");
        await WaitForQuery("?row.f.name=Café");

        await List.Locator("[data-slot=filter-tag] [data-slot=filter-tag-button]").ClickAsync();
        var editor = Page.GetByRole(AriaRole.Dialog, new() { Name = "Edit filter Name" });
        var op = editor.GetByLabel("Operator for Name");
        await Assertions.Expect(op.Locator("option")).ToHaveCountAsync(3);

        await op.SelectOptionAsync("startsWith");
        await WaitForQuery("?row.f.name.startsWith=Café");
        await ExpectNames("Café de la Gare", "Café des Arts", "Café Lumière");

        await op.SelectOptionAsync("endsWith");
        await WaitForQuery("?row.f.name.endsWith=Café");
        await ExpectNames("Espresso Nord Café", "Grano Café", "La Tostadora Café");

        // The row shows a rule it cannot edit as the placeholder of an empty field.
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(editor).ToBeHiddenAsync();
        await Assertions.Expect(NameField).ToHaveValueAsync("");
        await Assertions.Expect(NameField).ToHaveAttributeAsync("placeholder", "ends with Café");
        await Assertions.Expect(List.Locator("[data-slot=filter-tag]")).ToContainTextAsync("ends with");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task An_option_and_a_yes_no_field_combine_with_the_other_rules(string mode)
    {
        await Open(mode, Slug);

        await FilterRow.GetByRole(AriaRole.Combobox, new() { Name = "Value for Country" }).ClickAsync();
        await Page.GetByRole(AriaRole.Listbox).GetByRole(AriaRole.Option, new() { Name = "France" }).ClickAsync();
        await WaitForQueryContaining("row.f.country=");
        await ExpectNames("Café de la Gare", "Café des Arts", "Café Lumière", "Le Petit Torréfacteur");

        await FilterRow.GetByRole(AriaRole.Combobox, new() { Name = "Value for Active" }).ClickAsync();
        await Page.GetByRole(AriaRole.Listbox).GetByRole(AriaRole.Option, new() { Name = "No" }).ClickAsync();
        await WaitForQueryContaining("row.f.active=");
        await ExpectNames("Café de la Gare");
        await Assertions.Expect(List.Locator("[data-slot=filter-tag]")).ToHaveCountAsync(2);
    }

    [Theory]
    [InlineData("startsWith", new[] { "Café de la Gare", "Café des Arts", "Café Lumière" }, "starts with")]
    [InlineData("endsWith", new[] { "Espresso Nord Café", "Grano Café", "La Tostadora Café" }, "ends with")]
    public async Task A_static_page_reads_the_operator_from_the_URL_and_keeps_the_tags(string op, string[] expected, string label)
    {
        await Open("ssr", Slug, $"?row.f.name.{op}=Caf%C3%A9");

        await ExpectNames(expected);
        await Assertions.Expect(List.Locator("[data-slot=filter-tag]")).ToContainTextAsync(label);
        // The row needs an interactive page: a static one has none.
        await Assertions.Expect(FilterRow).ToHaveCountAsync(0);
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_filter_row_has_no_accessibility_violations(string mode)
    {
        await Open(mode, Slug);
        await NameField.FillAsync("Café");
        await WaitForQuery("?row.f.name=Café");
        await Assertions.Expect(FilterRow.GetByRole(AriaRole.Button, new() { Name = "Remove filter Name" })).ToBeVisibleAsync();

        await AssertNoAccessibilityViolations();
    }
}
