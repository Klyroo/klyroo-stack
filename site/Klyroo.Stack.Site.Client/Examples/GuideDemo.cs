using Klyroo.Guides;

namespace Klyroo.Stack.Site.Client.Examples;

/// <summary>The guides of the checklist example. The site registers them with <c>AddKlyrooGuides</c>, as an app does.</summary>
public static class GuideDemo
{
    public static readonly string[] Ids = ["example-profile", "example-notifications"];

    public static readonly IReadOnlyList<Guide> All =
    [
        new Guide(Ids[0])
        {
            Title = "Complete your profile",
            Description = "Your name is on every invoice.",
            Steps =
            [
                new("name") { Title = "Your name", Text = "Type it here, then press Next.", Target = "example-name", Interactive = true },
                new("save") { Title = "Save it", Text = "Click the button to finish.", Target = "example-save", Advance = GuideAdvance.TargetClick },
            ],
        },
        new Guide(Ids[1])
        {
            Title = "Choose your notifications",
            Description = "One email a day, or none.",
            Steps = [new("switch") { Title = "Turn the summary on or off", Target = "example-notifications", Interactive = true }],
        },
    ];
}
