namespace Klyroo.Stack.E2E;

/// <summary>The fields of Klyroo.Form that follow others: computed values, options that are loaded, and the checks of the whole model.</summary>
public class FormDependentFieldsTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Field(string form, string key) => Page.Locator($"[data-testid={form}] [data-form-field={key}]");

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task A_computed_total_follows_what_is_typed_and_cannot_be_typed_itself(string mode)
    {
        await Open(mode, "form-engine");
        var total = Field("form-computed", "Total").Locator("input");
        await Assertions.Expect(total).ToHaveValueAsync("350");
        await Assertions.Expect(total).Not.ToBeEditableAsync();
        await Assertions.Expect(total).ToBeEnabledAsync();

        await Field("form-computed", "Shipping").Locator("input").FillAsync("25.5");
        await Assertions.Expect(total).ToHaveValueAsync("365.5");

        await Page.GetByTestId("form-computed").GetByLabel("Quantity").First.FillAsync("9");
        await Assertions.Expect(total).ToHaveValueAsync("1415.5");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Options_load_again_for_another_country_and_a_failed_load_can_be_tried_again(string mode)
    {
        await Open(mode, "form-engine");
        var country = Field("form-loaded-options", "Country").Locator("select");
        var field = Field("form-loaded-options", "City");
        var city = field.Locator("select");
        await Assertions.Expect(city.Locator("option[value=lyon]")).ToHaveTextAsync("Lyon");
        await Assertions.Expect(city).ToHaveValueAsync("lyon");

        await country.SelectOptionAsync("IT");
        await Assertions.Expect(field).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(city.Locator("option[value=rome]")).ToHaveTextAsync("Rome");
        await Assertions.Expect(city).ToHaveValueAsync("");

        await country.SelectOptionAsync("XX");
        var retry = field.GetByRole(AriaRole.Button, new() { Name = "Try again" });
        await Assertions.Expect(retry).ToBeVisibleAsync();
        await AssertNoAccessibilityViolations();
        await retry.ClickAsync();
        await Assertions.Expect(field.Locator("[data-slot=form-options-status]")).ToHaveAttributeAsync("data-state", "loading");

        // The cities of a country chosen before are there at once.
        await country.SelectOptionAsync("IT");
        await Assertions.Expect(city.Locator("option[value=rome]")).ToHaveCountAsync(1);
        await city.SelectOptionAsync("rome");
        await Page.GetByTestId("form-loaded-options").GetByRole(AriaRole.Button, new() { Name = "Book" }).ClickAsync();
        await Assertions.Expect(Page.GetByTestId("form-loaded-options-result")).ToHaveTextAsync("Booked: rome, IT");
    }

    [Fact]
    public async Task A_static_page_waits_for_the_options()
    {
        await Open("ssr", "form-engine");

        await Assertions.Expect(Field("form-loaded-options", "City").Locator("option")).ToHaveTextAsync(["Select…", "Paris", "Lyon", "Lille"]);
        await Assertions.Expect(Field("form-computed", "Total").Locator("input")).ToHaveValueAsync("350");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_service_is_asked_once_the_other_checks_pass(string mode)
    {
        await Open(mode, "form-engine");
        var form = Page.GetByTestId("form-model-check");
        var error = Field("form-model-check", "Rooms").Locator("[data-slot=form-field-error]");
        var book = form.GetByRole(AriaRole.Button, new() { Name = "Book" });
        await book.ClickAsync();
        await Assertions.Expect(error).ToHaveTextAsync("There are more rooms than guests");

        var rooms = Field("form-model-check", "Rooms").Locator("input");
        await rooms.FillAsync("4");
        await Assertions.Expect(error).ToHaveCountAsync(0);
        await book.ClickAsync();
        await Assertions.Expect(error).ToHaveTextAsync("Only three rooms are free");

        await rooms.FillAsync("3");
        await Assertions.Expect(error).ToHaveCountAsync(0);
        await book.ClickAsync();
        await Assertions.Expect(form.GetByText("3 rooms booked.")).ToBeVisibleAsync();
    }
}
