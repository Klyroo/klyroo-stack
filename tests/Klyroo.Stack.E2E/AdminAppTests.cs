namespace Klyroo.Stack.E2E;

/// <summary>
/// The typed customer form of the app <c>dotnet new klyroo-admin</c> generates: a <c>FormSchema&lt;CustomerForm&gt;</c> with a text, an email-like text, a
/// choice, a radio group and a number, opened in a drawer from the customer list (New customer) and from the page of one customer (Edit). Fill, validate,
/// submit and cancel in a real browser, with the circuit of the generated app (Interactive Server).
/// </summary>
public class AdminAppTests(PlaygroundServer server, GeneratedApps apps) : GeneratedAppTest(server, apps, "klyroo-admin")
{
    private ILocator NewCustomer => Page.GetByRole(AriaRole.Button, new() { Name = "New customer" });

    private static ILocator Company(ILocator dialog) => dialog.GetByRole(AriaRole.Textbox, new() { Name = "Company" });

    private static ILocator Contact(ILocator dialog) => dialog.GetByRole(AriaRole.Textbox, new() { Name = "Contact email" });

    private static ILocator Region(ILocator dialog) => dialog.GetByRole(AriaRole.Combobox, new() { Name = "Region" });

    private static ILocator Tier(ILocator dialog, string name) => dialog.GetByRole(AriaRole.Radio, new() { Name = name });

    private static ILocator Revenue(ILocator dialog) => dialog.GetByRole(AriaRole.Spinbutton, new() { Name = "Annual revenue (EUR)" });

    private ILocator Row(string name) => Page.GetByRole(AriaRole.Row).Filter(new() { HasText = name });

    // The rows come from the live page: once they are there, a click is not lost and does not have to be repeated.
    private async Task OpenCustomersAsync()
    {
        await OpenAsync("customers");
        await Assertions.Expect(Page.GetByRole(AriaRole.Row).Nth(5)).ToBeVisibleAsync(new() { Timeout = 30_000 });
    }

    [Fact]
    public async Task The_new_customer_form_starts_from_the_defaults_of_the_model_and_refuses_an_empty_one_with_one_summary()
    {
        await OpenCustomersAsync();
        var dialog = await OpenDialogAsync(NewCustomer, "New customer");

        await Assertions.Expect(Region(dialog)).ToHaveValueAsync("EMEA");
        await Assertions.Expect(Tier(dialog, "Plus")).ToBeCheckedAsync();
        await Assertions.Expect(Revenue(dialog)).ToHaveValueAsync("50000");

        await Submit(dialog).ClickAsync();

        await Assertions.Expect(Summary(dialog)).ToContainTextAsync("There are 2 errors to fix");
        await Assertions.Expect(SummaryItems(dialog)).ToHaveTextAsync(["Company: This field is required", "Contact email: This field is required"]);
        await Assertions.Expect(Company(dialog)).ToBeFocusedAsync();
        await Assertions.Expect(Company(dialog)).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await Summary(dialog).GetByRole(AriaRole.Button, new() { Name = "Contact email: This field is required" }).ClickAsync();
        await Assertions.Expect(Contact(dialog)).ToBeFocusedAsync();
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task The_annual_revenue_is_checked_against_its_range()
    {
        await OpenCustomersAsync();
        var dialog = await OpenDialogAsync(NewCustomer, "New customer");
        await Company(dialog).FillAsync(Unique("Range"));
        await Contact(dialog).FillAsync("range@example.com");

        await Revenue(dialog).FillAsync("-1");
        await Submit(dialog).ClickAsync();
        await Assertions.Expect(SummaryItems(dialog)).ToHaveTextAsync(["Annual revenue (EUR): Value must be at least 0"]);
        await Assertions.Expect(Revenue(dialog)).ToBeFocusedAsync();

        await Revenue(dialog).FillAsync("10000001");
        await Submit(dialog).ClickAsync();
        await Assertions.Expect(SummaryItems(dialog)).ToHaveTextAsync(["Annual revenue (EUR): Value must be at most 10000000"]);
        await Assertions.Expect(Revenue(dialog)).ToBeFocusedAsync();

        await Revenue(dialog).FillAsync("120000");
        await Assertions.Expect(Summary(dialog)).ToHaveCountAsync(0);
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task The_radio_group_follows_the_keyboard_and_the_choice_is_what_the_list_shows_after_submitting()
    {
        await OpenCustomersAsync();
        var name = Unique("Zeta");
        var dialog = await OpenDialogAsync(NewCustomer, "New customer");
        await Company(dialog).FillAsync(name);
        await Contact(dialog).FillAsync("zeta@example.com");
        await Region(dialog).SelectOptionAsync("APAC");

        // Plus is the default: the arrow moves the choice to the next radio and checks it.
        await Tier(dialog, "Plus").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Tier(dialog, "Enterprise")).ToBeCheckedAsync();
        await Assertions.Expect(Tier(dialog, "Plus")).Not.ToBeCheckedAsync();

        // The biggest revenue sorts first (the list is sorted by revenue, descending).
        await Revenue(dialog).FillAsync("9000000");
        await Submit(dialog).ClickAsync();

        await Assertions.Expect(dialog).ToBeHiddenAsync();
        var row = Row(name);
        await Assertions.Expect(row).ToHaveCountAsync(1);
        await Assertions.Expect(row).ToContainTextAsync("APAC");
        await Assertions.Expect(row).ToContainTextAsync("9,000,000");
        await Assertions.Expect(Page.GetByText("Customer created")).ToBeVisibleAsync();
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task Cancel_and_Escape_close_the_drawer_without_adding_a_customer()
    {
        await OpenCustomersAsync();
        var name = Unique("Cancelled");
        var dialog = await OpenDialogAsync(NewCustomer, "New customer");
        await Company(dialog).FillAsync(name);
        await Tier(dialog, "Standard").CheckAsync();
        await dialog.Locator("[data-slot=form-action-cancel]").ClickAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync();

        dialog = await OpenDialogAsync(NewCustomer, "New customer");
        await Assertions.Expect(Company(dialog)).ToHaveValueAsync("");
        await Assertions.Expect(Tier(dialog, "Plus")).ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToBeHiddenAsync();
        await Assertions.Expect(Row(name)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edit_on_the_customer_page_shows_the_saved_values_validates_them_and_updates_the_page()
    {
        await OpenAsync("customers/00000000-0000-0000-0000-000000000001");
        // The heading says "Customer" until the row is there, and the button comes with the row.
        await Page.GetByRole(AriaRole.Button, new() { Name = "Edit" }).WaitForAsync();
        var name = await Page.GetByRole(AriaRole.Heading, new() { Level = 1 }).InnerTextAsync();
        var dialog = await OpenDialogAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Edit" }), $"Edit {name}");

        await Assertions.Expect(Company(dialog)).ToHaveValueAsync(name);
        await Assertions.Expect(Contact(dialog)).Not.ToHaveValueAsync("");

        await Contact(dialog).FillAsync("");
        await Submit(dialog).ClickAsync();
        await Assertions.Expect(SummaryItems(dialog)).ToHaveTextAsync(["Contact email: This field is required"]);
        await Assertions.Expect(Contact(dialog)).ToBeFocusedAsync();

        var contact = $"{Guid.NewGuid().ToString("N")[..6]}@edited.example";
        await Contact(dialog).FillAsync(contact);
        await Tier(dialog, "Enterprise").CheckAsync();
        await Submit(dialog).ClickAsync();

        await Assertions.Expect(dialog).ToBeHiddenAsync();
        await Assertions.Expect(Page.GetByText(contact).First).ToBeVisibleAsync();
        await Assertions.Expect(Page.GetByText("Customer updated")).ToBeVisibleAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(name);
        AssertNoConsoleErrors();
    }

    // ---- The database of the app: the same circuit from start to end, so the pages are changed with the links of the app.

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new() { Level = 1 });

    private ILocator Sync => Page.Locator("header [data-guide=sync]");

    // A click before the circuit is up does nothing, see OpenDialogAsync.
    private static async Task UntilAsync(Func<Task> act, Func<Task> check)
    {
        for (var attempt = 0; ; attempt++)
        {
            await act();
            try
            {
                await check();
                return;
            }
            catch (PlaywrightException) when (attempt < 7)
            {
                // Not yet: once more.
            }
        }
    }

    // A switch flips in the browser even before the circuit is up, and the app then never hears of it. The first answer of the API comes from the live page.
    private async Task OpenDataAsync()
    {
        await OpenAsync("data");
        await Assertions.Expect(Page.GetByRole(AriaRole.List, new() { Name = "Requests" })).ToContainTextAsync("200", new() { Timeout = 20_000 });
    }

    private async Task SetAsync(string name, bool on)
    {
        var toggle = Page.GetByRole(AriaRole.Switch, new() { Name = name });
        await UntilAsync(() => toggle.ClickAsync(), () => Assertions.Expect(toggle).ToBeCheckedAsync(new() { Checked = on, Timeout = 3_000 }));
    }

    private async Task RenameAsync(string name)
    {
        var dialog = await OpenDialogAsync(Page.GetByRole(AriaRole.Button, new() { Name = "Edit" }), $"Edit {await Heading.InnerTextAsync()}");
        await Company(dialog).FillAsync(name);
        await Submit(dialog).ClickAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_customer_whose_rows_are_there_already_opens_with_its_orders_and_its_notes()
    {
        await OpenDataAsync();
        var open = Page.GetByRole(AriaRole.Link, new() { Name = "Open the customer" });
        await UntilAsync(() => open.ClickAsync(), () => Assertions.Expect(Heading).ToHaveTextAsync("Acme Corp", new() { Timeout = 3_000 }));
        var notes = Page.GetByRole(AriaRole.Textbox, new() { Name = "Notes" });
        await notes.FillAsync("Call on Monday");
        await Assertions.Expect(Page.GetByText("Saved", new() { Exact = true })).ToHaveCountAsync(2);

        // The second time nothing is loaded, so nothing makes the page render again: its first render has to be complete.
        await Sync.ClickAsync();
        await open.ClickAsync();
        await Assertions.Expect(Heading).ToHaveTextAsync("Acme Corp");
        await Assertions.Expect(notes).ToHaveValueAsync("Call on Monday");
        await Assertions.Expect(Page.GetByText(new System.Text.RegularExpressions.Regex(@"^Order \d+, "))).ToHaveCountAsync(6);
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task A_change_that_the_API_refuses_is_undone_and_the_user_is_told()
    {
        await OpenDataAsync();
        await SetAsync("Refuse the changes", true);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Open the customer" }).ClickAsync();
        await Assertions.Expect(Heading).ToHaveTextAsync("Acme Corp");

        await RenameAsync("Refused Ltd");

        await Assertions.Expect(Page.GetByText("A change was undone")).ToBeVisibleAsync();
        await Assertions.Expect(Heading).ToHaveTextAsync("Acme Corp");
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task A_change_waits_for_the_network_and_two_people_who_renamed_a_customer_choose_the_name_to_keep()
    {
        await OpenDataAsync();
        await SetAsync("Network", false);
        await Assertions.Expect(Sync).ToHaveTextAsync("Offline");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Rename as a colleague" }).ClickAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Open the customer" }).ClickAsync();
        await Assertions.Expect(Heading).ToHaveTextAsync("Acme Corp");

        await RenameAsync("My Acme");
        await Assertions.Expect(Heading).ToHaveTextAsync("My Acme");
        await Assertions.Expect(Sync).ToHaveTextAsync("Offline, 1 waiting");

        await Sync.ClickAsync();
        await SetAsync("Network", true);
        await Assertions.Expect(Sync).ToHaveTextAsync("1 waiting");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Open the customer" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Keep mine" }).ClickAsync();

        await Assertions.Expect(Sync).ToHaveTextAsync("Saved");
        await Assertions.Expect(Heading).ToHaveTextAsync("My Acme");
        AssertNoConsoleErrors();
    }

    [Fact]
    public async Task The_assistant_fills_the_form_and_creates_the_customer_only_once_it_is_approved()
    {
        await OpenAsync("assistant");
        var approve = Page.GetByRole(AriaRole.Button, new() { Name = "Approve" });
        var prompt = Page.GetByPlaceholder("Ask about the customers");
        await UntilAsync(
            async () =>
            {
                await prompt.FillAsync("Add a customer called Red Kite in APAC");
                await prompt.PressAsync("Enter");
            },
            () => Assertions.Expect(Page.Locator(".assistant-chat [data-slot=messages], .assistant-chat [role=log]").First).ToContainTextAsync("Red Kite", new() { Timeout = 3_000 }));
        await Assertions.Expect(approve).ToBeVisibleAsync(new() { Timeout = 15_000 });
        await Assertions.Expect(Page.GetByRole(AriaRole.Textbox, new() { Name = "Company" })).ToHaveValueAsync("Red Kite");
        await Assertions.Expect(Page.GetByText("Customer created")).ToHaveCountAsync(0);

        await approve.ClickAsync();

        await Assertions.Expect(Page.GetByText("Customer created")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        AssertNoConsoleErrors();
    }
}
