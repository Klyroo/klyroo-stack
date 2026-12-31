using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Stack.Tests;

/// <summary>
/// Blazor reads the arguments of a browser event from JSON, with the constructor of their type. No code calls that constructor, so a trimmed app (every
/// published WebAssembly app) loses it unless a method of the library asks for it, and the event then throws. A test that runs untrimmed code cannot see it.
/// </summary>
public sealed class TrimmedEventTests
{
    public static TheoryData<string> Libraries => [.. new[] { "UI", "Table", "Form", "Charts", "Dashboard", "Display", "Spreadsheet", "Guides", "Agent" }.Select(name => "Klyroo." + name)];

    [Theory]
    [MemberData(nameof(Libraries))]
    public void The_arguments_of_a_custom_event_survive_trimming(string library)
    {
        var types = Assembly.Load(library).GetTypes();
        var events = types.SelectMany(t => t.GetCustomAttributes<EventHandlerAttribute>()).Select(e => e.EventArgsType).Where(t => t.Assembly == types[0].Assembly).Distinct();
        var kept = types
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .SelectMany(m => m.GetCustomAttributes<DynamicDependencyAttribute>())
            .Where(d => d.MemberTypes.HasFlag(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties))
            .Select(d => d.Type)
            .ToHashSet();

        Assert.Empty(events.Where(e => !kept.Contains(e)).Select(e => e.Name));
    }
}
