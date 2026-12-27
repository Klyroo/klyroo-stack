using System.Text.RegularExpressions;

namespace Klyroo.Stack.E2E;

/// <summary>
/// KlyAgentChat of Klyroo.Agent.Chat on <c>/components/agent-chat</c>, over AgentChatDemo, a simulated streaming IChatClient: sending and streaming, the
/// Markdown of an answer and of a hostile answer, Stop and Escape, the announcement of a finished answer, a rate limit with Retry, and the approval of a tool.
/// The chat streams, so it needs an interactive render mode; statically rendered it shows a placeholder.
/// </summary>
public class AgentChatTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator Chat => Page.GetByTestId("agent-chat");
    private ILocator Prompt => Chat.GetByRole(AriaRole.Textbox);
    private ILocator Assistant => Chat.Locator("[data-kly-agent-message=assistant]");
    private ILocator User => Chat.Locator("[data-kly-agent-message=user]");
    private ILocator Orders => Page.GetByTestId("agent-chat-orders");

    /// <summary>Writes down every value of <c>data-status</c> of the chat, in order: the streaming state of a short answer can be over before a polling assertion sees it.</summary>
    private Task RecordStatuses() => Chat.EvaluateAsync("""
        chat => {
          window.__statuses = [chat.getAttribute('data-status')];
          new MutationObserver(() => {
            const s = chat.getAttribute('data-status');
            if (window.__statuses.at(-1) !== s) window.__statuses.push(s);
          }).observe(chat, { attributes: true, attributeFilter: ['data-status'] });
        }
        """);

    private Task<string[]> Statuses() => Page.EvaluateAsync<string[]>("() => window.__statuses");

    /// <summary>Sends a message and waits until the chat shows it: from then on the chat is busy, so waiting for idle waits for the answer.</summary>
    private async Task Send(string text)
    {
        var sent = await User.CountAsync();
        await Prompt.FillAsync(text);
        await Prompt.PressAsync("Enter");
        await Assertions.Expect(User).ToHaveCountAsync(sent + 1, new() { Timeout = 15_000 });
    }

    private Task ExpectIdle() => Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "idle", new() { Timeout = 30_000 });

    private static string Squeeze(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task Agent_chat_page_has_no_accessibility_violations(string mode)
    {
        await Open(mode, "agent-chat");

        if (mode == "ssr")
        {
            // Static server rendering cannot stream: a placeholder instead of the chat.
            await Assertions.Expect(Page.Locator("[data-kly-agent-chat][data-static]")).ToBeVisibleAsync();
            await Assertions.Expect(Prompt).ToHaveCountAsync(0);
        }
        else
        {
            await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "idle");
        }
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Enter_sends_the_message_and_the_answer_streams_then_renders_its_Markdown(string mode)
    {
        await Open(mode, "agent-chat");
        await RecordStatuses();

        await Send("Hello there");

        await ExpectIdle();
        Assert.Contains("streaming", await Statuses());
        Assert.Equal("idle", (await Statuses())[^1]);
        await Assertions.Expect(User).ToHaveCountAsync(1);
        await Assertions.Expect(User.Last).ToContainTextAsync("Hello there");
        await Assertions.Expect(Prompt).ToHaveValueAsync("");
        var answer = Assistant.Last;
        await Assertions.Expect(answer.Locator("strong")).ToHaveTextAsync("place an order");
        await Assertions.Expect(answer.Locator("code")).ToHaveTextAsync("code");
        var link = answer.GetByRole(AriaRole.Link, new() { Name = "Markdown guide" });
        await Assertions.Expect(link).ToHaveAttributeAsync("href", "https://commonmark.org/help/");
        await Assertions.Expect(link).ToHaveAttributeAsync("target", "_blank");
        await Assertions.Expect(link).ToHaveAttributeAsync("rel", new Regex(@"(^|\s)noopener(\s|$)"));
        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Shift_enter_adds_a_line_without_sending(string mode)
    {
        await Open(mode, "agent-chat");

        await Prompt.FillAsync("first");
        await Prompt.PressAsync("Shift+Enter");
        await Prompt.PressAsync("KeyX");

        Assert.Equal("first\nx", await Prompt.InputValueAsync());
        await Assertions.Expect(User).ToHaveCountAsync(0);
        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "idle");
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Stop_and_Escape_end_the_answer_and_the_next_message_is_answered(string mode)
    {
        await Open(mode, "agent-chat");

        await Send("Write a long answer");
        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "streaming", new() { Timeout = 15_000 });
        await Assertions.Expect(Assistant.Last).ToContainTextAsync("word1", new() { Timeout = 10_000 });
        await Chat.GetByRole(AriaRole.Button, new() { Name = "Stop" }).ClickAsync();

        await ExpectIdle();
        await Assertions.Expect(Assistant.Last.Locator("[data-kly-agent-stopped]")).ToBeVisibleAsync();
        Assert.DoesNotContain("word120", await Assistant.Last.InnerTextAsync());
        await Assertions.Expect(Chat.Locator("[data-kly-agent-announcer]")).ToHaveTextAsync(new Regex(".+"));

        await Send("Another long one");
        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "streaming", new() { Timeout = 15_000 });
        await Assertions.Expect(Assistant.Last).ToContainTextAsync("word1", new() { Timeout = 10_000 });
        await Prompt.PressAsync("Escape");

        await ExpectIdle();
        await Assertions.Expect(Assistant.Locator("[data-kly-agent-stopped]")).ToHaveCountAsync(2);
        Assert.DoesNotContain("word120", await Assistant.Last.InnerTextAsync());

        await Send("Hello again");

        await ExpectIdle();
        await Assertions.Expect(User).ToHaveCountAsync(3);
        await Assertions.Expect(Assistant.Last.Locator("strong")).ToHaveTextAsync("place an order");
        await Assertions.Expect(Assistant.Last.Locator("[data-kly-agent-stopped]")).ToHaveCountAsync(0);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Live_region_announces_the_answer_once_when_it_is_complete(string mode)
    {
        await Open(mode, "agent-chat");
        var announce = Chat.Locator("[data-kly-chat-announce]");
        await Assertions.Expect(Chat.GetByRole(AriaRole.Log)).ToHaveAttributeAsync("aria-live", "off");
        await Assertions.Expect(announce).ToBeEmptyAsync();
        // Every text the polite region of the list takes, with the status of the chat at that moment.
        await Chat.EvaluateAsync("""
            chat => {
              const region = chat.querySelector('[data-kly-chat-announce]');
              window.__announced = [];
              new MutationObserver(() => window.__announced.push({ text: region.textContent.trim(), status: chat.getAttribute('data-status') }))
                .observe(region, { childList: true, subtree: true, characterData: true });
            }
            """);

        await Send("Hello there");
        await ExpectIdle();

        var answer = Squeeze(await Assistant.Last.Locator("[data-kly-chat-content]").InnerTextAsync());
        await Assertions.Expect(announce).ToHaveTextAsync(answer, new() { Timeout = 5_000 });
        // Give a second announcement the time to arrive, if there were one.
        await Page.WaitForTimeoutAsync(500);
        var texts = await Page.EvaluateAsync<string[]>("() => window.__announced.map(a => a.text).filter(t => t.length > 0)");
        Assert.Equal([answer], texts.Select(Squeeze).Distinct());
        Assert.Single(texts);
        Assert.Equal(0, await Page.EvaluateAsync<int>("() => window.__announced.filter(a => a.text.length > 0 && a.status !== 'idle').length"));
        // The polite region of the chat itself only speaks for approvals and stops.
        await Assertions.Expect(Chat.Locator("[data-kly-agent-announcer]")).ToBeEmptyAsync();
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Hostile_Markdown_runs_no_script_and_its_javascript_link_has_no_address(string mode)
    {
        var dialogs = new List<string>();
        Page.Dialog += async (_, dialog) =>
        {
            dialogs.Add(dialog.Message);
            await dialog.DismissAsync();
        };
        await Open(mode, "agent-chat");

        await Send("Show me unsafe Markdown");
        await ExpectIdle();

        var answer = Assistant.Last;
        // The raw HTML is text: no element, no handler.
        await Assertions.Expect(answer).ToContainTextAsync("<img src=x onerror=");
        await Assertions.Expect(answer.Locator("img")).ToHaveCountAsync(0);
        Assert.Equal(0, await Page.Locator("[onerror]").CountAsync());
        // The javascript: link keeps its text and loses its address.
        await Assertions.Expect(answer).ToContainTextAsync("click me");
        await Assertions.Expect(answer.Locator("a[href]")).ToHaveCountAsync(0);
        Assert.Equal(0, await Page.Locator("a[href^='javascript:' i]").CountAsync());
        await answer.GetByText("click me").ClickAsync();
        await Page.WaitForTimeoutAsync(300);
        Assert.Empty(dialogs);
        Assert.Equal(0, await Page.EvaluateAsync<int>("() => document.querySelectorAll('img[src=x]').length"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Rate_limit_shows_an_alert_and_Retry_answers(string mode)
    {
        await Open(mode, "agent-chat");

        await Send("Please fail once");

        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "error", new() { Timeout = 30_000 });
        var alert = Chat.GetByRole(AriaRole.Alert);
        await Assertions.Expect(alert).ToContainTextAsync("too many requests");
        await Assertions.Expect(alert.Locator("[data-kly-agent-error]")).ToHaveAttributeAsync("data-kly-agent-error", "rate-limited");
        // The text of the exception is never shown.
        await Assertions.Expect(Chat).Not.ToContainTextAsync("simulated");
        await AssertNoAccessibilityViolations();

        await alert.GetByRole(AriaRole.Button, new() { Name = "Retry" }).ClickAsync();

        await ExpectIdle();
        await Assertions.Expect(Chat.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await Assertions.Expect(Assistant.Last).ToContainTextAsync("This time it worked.");
        await Assertions.Expect(User).ToHaveCountAsync(1);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Tool_waits_for_approval_and_runs_after_Approve_only(string mode)
    {
        await Open(mode, "agent-chat");
        var announcer = Chat.Locator("[data-kly-agent-announcer]");
        await Assertions.Expect(Orders).ToHaveTextAsync("Orders placed: 0");

        await Send("Order 3 mugs");

        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "awaiting-approval", new() { Timeout = 30_000 });
        var tool = Chat.Locator("[data-kly-agent-tool=place_order]").Last;
        await Assertions.Expect(tool).ToHaveAttributeAsync("data-tool-state", "awaiting-approval");
        await Assertions.Expect(announcer).ToContainTextAsync("approval");
        await AssertNoAccessibilityViolations();
        await tool.Locator("[data-kly-agent-deny]").ClickAsync();

        await ExpectIdle();
        await Assertions.Expect(tool).ToHaveAttributeAsync("data-tool-state", "denied");
        await Assertions.Expect(Assistant.Last).ToContainTextAsync("I did not place the order");
        await Assertions.Expect(Orders).ToHaveTextAsync("Orders placed: 0");

        await Send("Order 2 mugs");

        await Assertions.Expect(Chat).ToHaveAttributeAsync("data-status", "awaiting-approval", new() { Timeout = 30_000 });
        var second = Chat.Locator("[data-kly-agent-tool=place_order]").Last;
        await Assertions.Expect(Chat.Locator("[data-kly-agent-tool=place_order]")).ToHaveCountAsync(2);
        await Assertions.Expect(Orders).ToHaveTextAsync("Orders placed: 0");
        await second.Locator("[data-kly-agent-approve]").ClickAsync();

        await ExpectIdle();
        await Assertions.Expect(second).ToHaveAttributeAsync("data-tool-state", "completed");
        await Assertions.Expect(Orders).ToHaveTextAsync("Orders placed: 1");
        await Assertions.Expect(Assistant.Last.Locator("strong")).ToContainTextAsync("Order 2001 placed: 2 × mug.");
    }
}
