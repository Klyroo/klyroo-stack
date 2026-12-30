namespace Klyroo.Playground.Data;

/// <summary>The guides of the checklist of the guides playground. They point at the sample app of that page, and the progress stays in the local storage of the browser.</summary>
public static class SampleGuides
{
    public const string CreateProject = "create-project";
    public const string FindProject = "find-project";
    public const string InviteTeam = "invite-team";

    public static readonly IReadOnlyList<Guide> All =
    [
        new Guide(CreateProject)
        {
            Title = "Create a project",
            Description = "Name it and add it to the list.",
            Steps =
            [
                new("form") { Title = "Name your project", Text = "Type a name and add it. The guide goes on when the project is saved.", Target = "project-form", Advance = GuideAdvance.App },
                new("list") { Title = "Here it is", Text = "New projects come first.", Target = "project-list", Placement = GuidePlacement.Top },
            ],
        },
        new Guide(FindProject)
        {
            Title = "Find a project",
            Description = "Filter the list by name.",
            Steps = [new("search") { Title = "Type a few letters", Text = "The list follows. Try it, then press Done.", Target = "project-search", Interactive = true }],
        },
        new Guide(InviteTeam)
        {
            Title = "Invite your team",
            Description = "Work on the same projects.",
            Steps = [new("invite") { Title = "Click Invite", Text = "This step has no Next button: the click is the answer.", Target = "invite", Advance = GuideAdvance.TargetClick }],
        },
    ];
}
