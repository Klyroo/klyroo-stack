using Klyroo.Agent.Chat;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class Catalog
{
    /// <summary>Components of the Klyroo.Agent.Chat package: the Package of their bundle entry is Klyroo.Agent.Chat.</summary>
    private static readonly ComponentDoc[] AgentLib =
    [
        new("agent-chat", "AgentChat", "Agent", "A streaming chat for any Microsoft.Extensions.AI IChatClient (KlyAgentChat), drawn with the chat components of Klyroo.UI. The answer streams in as safe Markdown, Stop and Escape cancel it, tool calls are cards with their input and output, a tool that needs approval waits for Approve or Deny in the answer, and a failed request shows why with Retry. The state behind it is AgentChatSession of Klyroo.Agent.AI. The package is an add-on that Klyroo.Stack does not include: register it with AddKlyrooAgentChat.",
            [new("Streaming, approval and errors", typeof(Examples.AgentChatExample), "The model here is a simulated IChatClient that streams canned answers word by word. Enter sends and Shift+Enter adds a line; while the answer streams the send button is Stop, and Escape does the same. The place_order tool is wrapped in ApprovalRequiredAIFunction, so the answer pauses on a card with Approve and Deny, and the order count under the chat only changes after Approve. The answer is Markdown rendered with raw HTML as text, links limited to http, https and mailto and opened with rel=\"noopener noreferrer nofollow\". The conversation is a log that is not live, and the finished answer is announced once. A rate limit (429) shows an alert with Retry. Statically rendered the chat shows a placeholder: it needs an interactive render mode.")],
            [typeof(KlyAgentChat)]),
    ];
}
