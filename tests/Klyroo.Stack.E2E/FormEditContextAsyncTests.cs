using System.Text.RegularExpressions;

namespace Klyroo.Stack.E2E;

/// <summary>
/// An EditForm of Blazor around a field of Klyroo.Form tied with <c>FormEditContext.Attach</c>, on <c>/components/form-engine</c>: the username has an
/// asynchronous rule (a simulated service that answers in 800 ms, and says ada and admin are taken). The submit of the EditForm calls ValidateAsync of the
/// edit context, which waits for the rule: OnInvalidSubmit and the message in ValidationMessage and ValidationSummary for a taken name, OnValidSubmit only
/// once the service answered for a free one. Leaving the field shows its check as pending in the edit context, and the form reports its changes to the
/// edit context, so IsModified and the modified class follow the typing. The rule runs in the interactive render modes only.
/// </summary>
/// <remarks>
/// The submits press Enter in the field. A click on the button right after typing is not used: leaving the field shows "Checking…" under it (the field
/// is now touched), which moves the button down by a line; in WebAssembly that render lands between the mouse down and up, so the click is lost.
/// </remarks>
public class FormEditContextAsyncTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Example => Page.GetByTestId("form-edit-form-async");
    private ILocator Username => Example.Locator("[data-form-field='Username'] input");
    private ILocator Outcome => Page.GetByTestId("form-edit-form-async-outcome");
    private ILocator Message => Page.GetByTestId("form-edit-form-async-message").Locator(".validation-message");
    private ILocator Summary => Page.GetByTestId("form-edit-form-async-summary").Locator(".validation-errors");
    private ILocator Modified => Page.GetByTestId("form-edit-form-async-modified");
    private ILocator Pending => Page.GetByTestId("form-edit-form-async-pending");
    private ILocator Classes => Page.GetByTestId("form-edit-form-async-classes");
    private ILocator Calls => Page.GetByTestId("form-edit-form-async-calls");

    private static Regex Class(string name) => new($@"(^|\s){name}(\s|$)");

    /// <summary>
    /// Starts writing down, at each change of the example, the number of service calls and the outcome, so a test can tell what the page showed
    /// while the service had not answered, however briefly, and that OnValidSubmit never ran, not only that it has not run yet.
    /// </summary>
    private Task RecordStates() => Example.EvaluateAsync(
        """
        example => {
          const seen = window.__states = [];
          const read = () => {
            const state = example.querySelector('[data-testid=form-edit-form-async-calls]').textContent.trim() + '|' + example.querySelector('[data-testid=form-edit-form-async-outcome]').textContent.trim();
            if (seen[seen.length - 1] !== state) seen.push(state);
          };
          read();
          new MutationObserver(read).observe(example, { childList: true, subtree: true, characterData: true });
        }
        """);

    private Task<string[]> States() => Page.EvaluateAsync<string[]>("() => window.__states");

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Submit_of_the_EditForm_waits_for_the_async_rule_and_shows_its_message_instead_of_calling_OnValidSubmit(string mode)
    {
        await Open(mode, "form-engine");
        await RecordStates();
        await Username.FillAsync("ada");

        await Username.PressAsync("Enter");

        await Assertions.Expect(Outcome).ToHaveTextAsync("Fix the errors above.");
        await Assertions.Expect(Message).ToHaveTextAsync("This username is taken");
        await Assertions.Expect(Summary).ToContainTextAsync("This username is taken");
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("invalid"));
        // The service answered once, and OnValidSubmit never ran.
        await Assertions.Expect(Calls).ToHaveTextAsync("1");
        Assert.DoesNotContain(await States(), s => s.Contains("created", StringComparison.Ordinal));
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Submit_of_a_free_username_calls_OnValidSubmit_once_the_service_has_answered(string mode)
    {
        await Open(mode, "form-engine");
        await RecordStates();
        await Username.FillAsync("grace");

        await Username.PressAsync("Enter");

        await Assertions.Expect(Outcome).ToHaveTextAsync("Account grace created.");
        // The submit called the service and showed nothing for 800 ms, until it answered: then OnValidSubmit ran, once.
        var states = await States();
        Assert.Equal(["0|", "1|", "1|Account grace created."], states);
        await Assertions.Expect(Message).ToHaveCountAsync(0);
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("valid"));
        // OnValidSubmit marks the edit context unmodified, as an app does after a save.
        await Assertions.Expect(Modified).ToHaveTextAsync("No");
        await Assertions.Expect(Classes).Not.ToHaveTextAsync(Class("modified"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Typing_marks_the_field_modified_and_leaving_it_shows_its_check_as_pending(string mode)
    {
        await Open(mode, "form-engine");
        await Assertions.Expect(Modified).ToHaveTextAsync("No");
        await Assertions.Expect(Modified).ToHaveAttributeAsync("data-modified", "false");
        await Assertions.Expect(Classes).Not.ToHaveTextAsync(Class("modified"));

        // One input event: keys sent one by one to a circuit can be overtaken by the render of an earlier one, which writes the older value back.
        await Username.FillAsync("admin");
        await Assertions.Expect(Username).ToHaveValueAsync("admin");

        await Assertions.Expect(Modified).ToHaveTextAsync("Yes");
        await Assertions.Expect(Modified).ToHaveAttributeAsync("data-modified", "true");
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("modified"));

        // Leaving the field starts its rule: the edit context shows it as pending, with the pending class, until the service answers.
        await Username.PressAsync("Tab");

        await Assertions.Expect(Pending).ToHaveTextAsync("Checking the username…");
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("pending"));
        await Assertions.Expect(Pending).ToHaveTextAsync("Idle");
        await Assertions.Expect(Message).ToHaveTextAsync("This username is taken");
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("invalid"));
        await Assertions.Expect(Classes).ToHaveTextAsync(Class("modified"));
        // Nothing was submitted.
        await Assertions.Expect(Outcome).ToBeEmptyAsync();
    }
}
