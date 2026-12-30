using System.Text;
using Klyroo.UI;

namespace Klyroo.Docs.Site.Content;

/// <summary>A theme the chart gallery can be seen in: real Klyroo.UI palettes, and the C# that sets them.</summary>
public sealed record ChartTheme(string Id, string Name, KlyColorOptions Colors)
{
    /// <summary>The class that gives an element the colors of the theme (<see cref="KlyThemeStyle.Scope"/> writes them for it).</summary>
    public string Class => "cg-theme-" + Id;

    /// <summary>What an app writes to have this theme.</summary>
    public string Code
    {
        get
        {
            var roles = KlyColorOptions.BuiltInNames.Select(name => (Role: Capital(name), Palette: Of(name))).Where(r => !r.Palette.IsKlyroo).ToList();
            if (roles.Count == 0) return "// The colors of Klyroo.UI: nothing to set.\nbuilder.Services.AddKlyrooUi();";
            var code = new StringBuilder("builder.Services.AddKlyrooUi(options =>\n{\n");
            foreach (var (role, palette) in roles) code.Append($"    options.Colors.{role} = KlyPalette.{Capital(palette.Name)};\n");
            return code.Append("});").ToString();
        }
    }

    private KlyPalette Of(string role) => role switch
    {
        "primary" => Colors.Primary,
        "secondary" => Colors.Secondary,
        "success" => Colors.Success,
        "info" => Colors.Info,
        "warning" => Colors.Warning,
        "error" => Colors.Error,
        _ => Colors.Neutral,
    };

    private static string Capital(string name) => char.ToUpperInvariant(name[0]) + name[1..];
}

/// <summary>
/// The themes of the chart gallery. A chart takes its colors from the <c>--klyroo-*</c> variables of the element it is in, so the page writes one block of variables per theme and
/// the switch only changes a class: nothing is drawn again. Success stays a green and error a red in all of them, since some charts use them for a rise and a fall.
/// </summary>
public static class ChartThemes
{
    public static readonly IReadOnlyList<ChartTheme> All =
    [
        new("klyroo", "Klyroo", new()),
        new("ocean", "Ocean", new() { Primary = KlyPalette.Blue, Secondary = KlyPalette.Cyan, Info = KlyPalette.Indigo, Success = KlyPalette.Teal, Neutral = KlyPalette.Slate }),
        new("violet", "Violet", new() { Primary = KlyPalette.Violet, Secondary = KlyPalette.Pink, Info = KlyPalette.Sky, Success = KlyPalette.Emerald, Neutral = KlyPalette.Mauve }),
        new("forest", "Forest", new() { Primary = KlyPalette.Green, Secondary = KlyPalette.Amber, Info = KlyPalette.Teal, Success = KlyPalette.Lime, Warning = KlyPalette.Orange, Neutral = KlyPalette.Olive }),
        new("sunset", "Sunset", new() { Primary = KlyPalette.Orange, Secondary = KlyPalette.Fuchsia, Info = KlyPalette.Purple, Warning = KlyPalette.Yellow, Error = KlyPalette.Rose, Neutral = KlyPalette.Stone }),
        new("rose", "Rose", new() { Primary = KlyPalette.Rose, Secondary = KlyPalette.Indigo, Info = KlyPalette.Cyan, Success = KlyPalette.Emerald, Neutral = KlyPalette.Zinc }),
        new("lagoon", "Lagoon", new() { Primary = KlyPalette.Teal, Secondary = KlyPalette.Orange, Info = KlyPalette.Blue, Success = KlyPalette.Green, Warning = KlyPalette.Yellow, Neutral = KlyPalette.Mist }),
        new("graphite", "Graphite", new() { Primary = KlyPalette.Slate, Secondary = KlyPalette.Sky, Info = KlyPalette.Violet, Success = KlyPalette.Emerald, Neutral = KlyPalette.Neutral }),
    ];
}
