using Klyroo.UI;

namespace KlyrooAdminApp.Services;

/// <summary>One meaning per color for the whole app. The text is always there too: a color alone says nothing to someone who does not see it.</summary>
public static class StatusColors
{
    public static KlyColor OfHealth(int health) => health switch
    {
        < Choices.AtRisk => KlyColor.Error,
        < 70 => KlyColor.Warning,
        _ => KlyColor.Success,
    };

    public static KlyColor OfOrder(string status) => status switch
    {
        "New" => KlyColor.Info,
        "Paid" => KlyColor.Primary,
        "Shipped" => KlyColor.Success,
        _ => KlyColor.Neutral,
    };
}
