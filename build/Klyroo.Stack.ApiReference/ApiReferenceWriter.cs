using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Klyroo.Stack.ApiReference;

/// <summary>
/// Writes the API reference of a repository: one section per assembly, the public types of each grouped by kind and sorted by
/// namespace and name, and for each type its summary and one table per kind of member, sorted by name (overloads keep their
/// declaration order). The output only depends on the assemblies and their XML documentation, so it is the same on every machine.
/// </summary>
public static class ApiReferenceWriter
{
    /// <summary>The line under the title of every page.</summary>
    public const string Notice = "> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.";

    private enum Section { Components, Static, Classes, Records, Structs, Interfaces, Enums, Delegates }

    private static readonly string[] SectionTitles =
        ["Components", "Static classes and extensions", "Classes", "Records", "Structs", "Interfaces", "Enums", "Delegates"];

    private static readonly SymbolDisplayFormat TypeFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
            | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    private static readonly SymbolDisplayFormat NamespaceFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    /// <summary>Renders the page of <paramref name="repository"/> from <paramref name="assemblies"/>, which must hold its projects.</summary>
    public static string Render(ApiReferenceRepository repository, ApiAssemblies assemblies)
    {
        var blocks = new List<string> { $"# {repository.Title} API reference", Notice };
        foreach (var project in repository.Projects)
        {
            var assembly = assemblies[project];
            var types = PublicTypes(assembly.GlobalNamespace)
                .OrderBy(t => t.ContainingNamespace.ToDisplayString(NamespaceFormat), StringComparer.Ordinal)
                .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => t.Name, StringComparer.Ordinal)
                .ThenBy(t => t.Arity)
                .ThenBy(t => t.ToDisplayString(TypeFormat), StringComparer.Ordinal)
                .GroupBy(SectionOf)
                .OrderBy(g => g.Key)
                .ToList();

            blocks.Add($"## {assembly.Name}");
            blocks.Add(string.Join(" · ", types.Select(g => $"{SectionTitles[(int)g.Key]} ({g.Count()})")));
            foreach (var section in types)
            {
                blocks.Add($"### {SectionTitles[(int)section.Key]}");
                foreach (var type in section) blocks.AddRange(TypeBlocks(type, section.Key, assemblies.Docs));
            }
        }
        return string.Join("\n\n", blocks.Where(b => b.Length > 0)) + "\n";
    }

    /// <summary>The public types under a namespace or a type that belong to the supported API, nested types included.</summary>
    internal static IEnumerable<INamedTypeSymbol> PublicTypes(INamespaceOrTypeSymbol container)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamespaceSymbol ns)
            {
                foreach (var type in PublicTypes(ns)) yield return type;
            }
            else if (member is INamedTypeSymbol type && IsVisible(type) && !IsHidden(type))
            {
                yield return type;
                foreach (var nested in PublicTypes(type)) yield return nested;
            }
        }
    }

    private static bool IsVisible(INamedTypeSymbol type)
    {
        for (var t = type; t is not null; t = t.ContainingType)
        {
            if (t.DeclaredAccessibility != Accessibility.Public) return false;
        }
        return true;
    }

    /// <summary>
    /// Compiler-generated types and members (record plumbing, Razor helpers, embedded attributes) are not API, and neither is what the
    /// source marks <c>[EditorBrowsable(EditorBrowsableState.Never)]</c> or puts in a namespace named <c>Internal</c>: it is public
    /// only because generated code or a sibling package needs it (docs/versioning.md).
    /// </summary>
    private static bool IsHidden(ISymbol symbol) =>
        symbol.IsImplicitlyDeclared
        || IsMarkedInfrastructure(symbol)
        || (symbol is INamedTypeSymbol { ContainingNamespace.Name: "Internal" })
        || symbol.Name.StartsWith('<')
        || (symbol is INamedTypeSymbol && symbol.Name.StartsWith('_'))
        || symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() is "System.Runtime.CompilerServices.CompilerGeneratedAttribute"
            or "Microsoft.CodeAnalysis.EmbeddedAttribute");

    private static bool IsMarkedInfrastructure(ISymbol symbol) => symbol.GetAttributes().Any(a =>
        a.AttributeClass?.ToDisplayString() == "System.ComponentModel.EditorBrowsableAttribute"
        && a.ConstructorArguments is [{ Value: (int)System.ComponentModel.EditorBrowsableState.Never }]);

    private static Section SectionOf(INamedTypeSymbol type) => type.TypeKind switch
    {
        TypeKind.Enum => Section.Enums,
        TypeKind.Delegate => Section.Delegates,
        TypeKind.Interface => Section.Interfaces,
        TypeKind.Struct => Section.Structs,
        _ when type.IsStatic => Section.Static,
        _ when IsComponent(type) => Section.Components,
        _ when type.IsRecord => Section.Records,
        _ => Section.Classes,
    };

    internal static bool IsComponent(INamedTypeSymbol type)
    {
        for (var t = type.BaseType; t is not null; t = t.BaseType)
        {
            if (t.ToDisplayString() == "Microsoft.AspNetCore.Components.ComponentBase") return true;
        }
        return type.AllInterfaces.Any(i => i.ToDisplayString() == "Microsoft.AspNetCore.Components.IComponent");
    }

    private static string KindOf(INamedTypeSymbol type, Section section) => section switch
    {
        Section.Components => "component",
        Section.Static => "service",
        Section.Records => "record",
        Section.Structs => "struct",
        Section.Interfaces => "interface",
        Section.Enums => "enum",
        Section.Delegates => "delegate",
        _ => "class",
    };

    private static IEnumerable<string> TypeBlocks(INamedTypeSymbol type, Section section, DocStore docs)
    {
        yield return $"#### {Code(type.ToDisplayString(TypeFormat))}";

        var header = $"{Code(type.ContainingNamespace.ToDisplayString(NamespaceFormat))} · {KindOf(type, section)}";
        var baseType = type.BaseType;
        if (baseType is not null && (section == Section.Components || section is Section.Classes or Section.Records && baseType.SpecialType != SpecialType.System_Object))
        {
            header += $" · inherits {Code(Display(baseType, nullable: false))}";
        }
        yield return header;
        yield return Describe(type, docs);

        if (section == Section.Enums)
        {
            yield return Table(["Value", "Description"], type.GetMembers().OfType<IFieldSymbol>()
                .Where(f => f.HasConstantValue && !IsHidden(f))
                .Select(f => new[] { Code(f.Name), Describe(f, docs) }));
            yield break;
        }
        if (section == Section.Delegates)
        {
            var invoke = type.DelegateInvokeMethod!;
            yield return $"```csharp\ndelegate {Returns(invoke)} {TypeName(type)}{Parameters(invoke)};\n```";
            yield break;
        }

        var members = type.GetMembers().Where(m => IsApi(m, type, section, docs))
            .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Name, StringComparer.Ordinal)
            .ThenBy(m => m is IMethodSymbol method ? method.Parameters.Length : m is IPropertySymbol property ? property.Parameters.Length : 0)
            .ToList();
        var properties = members.OfType<IPropertySymbol>().ToList();
        if (section == Section.Components)
        {
            var parameters = properties.Where(IsParameter).ToList();
            properties = properties.Except(parameters, SymbolEqualityComparer.Default).Cast<IPropertySymbol>().ToList();
            yield return Table(["Parameter", "Type", "Description"], parameters.Select(p => new[] { Code(p.Name), Code(Display(p.Type)), Describe(p, docs) }));
            if (baseType is not null && baseType.ToDisplayString() != "Microsoft.AspNetCore.Components.ComponentBase")
            {
                yield return $"Also accepts the parameters of {Code(Display(baseType, nullable: false))}.";
            }
        }

        yield return Table(["Constructor", "Description"], members.OfType<IMethodSymbol>()
            .Where(m => m.MethodKind == MethodKind.Constructor)
            .Select(m => new[] { Code(TypeName(type) + Parameters(m)), Describe(m, docs) }));
        yield return Table(["Field", "Type", "Description"], members.OfType<IFieldSymbol>()
            .Select(f => new[] { Code(FieldName(f)), Code(Display(f.Type)), Describe(f, docs) }));
        yield return Table(["Property", "Type", "Description"], properties
            .Select(p => new[] { Code(Static(p) + PropertyName(p)) + Accessors(p), Code(Display(p.Type)), Describe(p, docs) }));
        yield return Table(["Event", "Type", "Description"], members.OfType<IEventSymbol>()
            .Select(e => new[] { Code(Static(e) + e.Name), Code(Display(e.Type)), Describe(e, docs) }));
        yield return Table(["Method", "Returns", "Description"], members.OfType<IMethodSymbol>()
            .Where(m => m.MethodKind == MethodKind.Ordinary)
            .Select(m => new[] { Code(Static(m) + MethodName(m) + Parameters(m)), Code(Returns(m)), Describe(m, docs) }));
        yield return Table(["Operator", "Returns", "Description"], members.OfType<IMethodSymbol>()
            .Where(m => m.MethodKind is MethodKind.UserDefinedOperator or MethodKind.Conversion)
            .Select(m => new[] { Code(OperatorName(m) + Parameters(m)), Code(Returns(m)), Describe(m, docs) }));
    }

    /// <summary>
    /// Whether a member of a type is part of the reference: public and written in the source. Left out: the members a record
    /// synthesizes (<c>ToString</c>, <c>Equals</c>, <c>GetHashCode</c>, <c>Deconstruct</c>) even when the record declares them, the
    /// overrides of <c>object</c> that only inherit their documentation, the members of a component that implement the framework
    /// (<c>SetParametersAsync</c>, <c>Dispose</c>), and the constructors without a description (the implicit parameterless one).
    /// </summary>
    private static bool IsApi(ISymbol member, INamedTypeSymbol type, Section section, DocStore docs)
    {
        if (member.DeclaredAccessibility != Accessibility.Public || IsHidden(member) || member is INamedTypeSymbol) return false;
        switch (member)
        {
            case IMethodSymbol method:
                if (method.MethodKind is not (MethodKind.Ordinary or MethodKind.Constructor or MethodKind.UserDefinedOperator or MethodKind.Conversion)) return false;
                if (method.MethodKind == MethodKind.Constructor) return !method.IsStatic && docs.Summary(method).Length > 0;
                if (method.Name is "Equals" or "GetHashCode" or "ToString" or "Deconstruct" or "PrintMembers" && IsRecord(type)) return false;
                if (method.Name is "Equals" or "GetHashCode" or "ToString" && !docs.HasOwnSummary(method)) return false;
                if (method.IsOverride && !IsKlyroo(method.OverriddenMethod) && (section == Section.Components || !docs.HasOwnSummary(method))) return false;
                if (section == Section.Components && ImplementsFrameworkMember(method, type)) return false;
                return true;
            case IPropertySymbol property:
                return section != Section.Components || !property.IsOverride || IsKlyroo(property.OverriddenProperty);
            case IFieldSymbol:
            case IEventSymbol:
                return true;
            default:
                return false;
        }
    }

    /// <summary>A record class, or a record struct: in metadata, a struct whose equality operator the compiler wrote.</summary>
    private static bool IsRecord(INamedTypeSymbol type) =>
        type.IsRecord || type.TypeKind == TypeKind.Struct && type.GetMembers(WellKnownMemberNames.EqualityOperatorName).Any(m =>
            m.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute"));

    private static string TypeName(INamedTypeSymbol type) =>
        type.TypeParameters.Length == 0 ? type.Name : $"{type.Name}<{string.Join(", ", type.TypeParameters.Select(t => t.Name))}>";

    private static bool IsKlyroo(ISymbol? symbol) => symbol?.ContainingAssembly?.Name.StartsWith("Klyroo.", StringComparison.Ordinal) == true;

    private static bool ImplementsFrameworkMember(IMethodSymbol method, INamedTypeSymbol type) =>
        type.AllInterfaces.Where(i => !IsKlyroo(i)).SelectMany(i => i.GetMembers(method.Name))
            .Any(m => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(m), method));

    private static bool IsParameter(IPropertySymbol property) =>
        property.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "Microsoft.AspNetCore.Components.ParameterAttribute");

    private static string Static(ISymbol member) => member.IsStatic ? "static " : "";

    private static string FieldName(IFieldSymbol field)
    {
        if (field.IsConst) return $"const {field.Name} = {Literal(field.ConstantValue, field.Type)}";
        return (field.IsStatic ? "static " : "") + (field.IsReadOnly ? "readonly " : "") + field.Name;
    }

    private static string PropertyName(IPropertySymbol property) =>
        property.IsIndexer ? "this[" + string.Join(", ", property.Parameters.Select(Parameter)) + "]" : property.Name;

    private static string Accessors(IPropertySymbol property)
    {
        if (property.SetMethod is not { DeclaredAccessibility: Accessibility.Public } setter) return property.IsRequired ? " (required)" : "";
        var required = property.IsRequired ? "required " : "";
        return setter.IsInitOnly ? $" ({required}init)" : $" ({required}get, set)";
    }

    private static string MethodName(IMethodSymbol method) =>
        method.TypeParameters.Length == 0 ? method.Name : $"{method.Name}<{string.Join(", ", method.TypeParameters.Select(t => t.Name))}>";

    private static string OperatorName(IMethodSymbol method)
    {
        if (method.MethodKind == MethodKind.Conversion)
        {
            return $"{(method.Name == WellKnownMemberNames.ImplicitConversionName ? "implicit" : "explicit")} operator {Display(method.ReturnType)}";
        }
        return "operator " + (SyntaxFacts.GetOperatorKind(method.Name) is var kind && kind != SyntaxKind.None ? SyntaxFacts.GetText(kind) : method.Name);
    }

    private static string Returns(IMethodSymbol method) =>
        (method.ReturnsByRef ? "ref " : method.ReturnsByRefReadonly ? "ref readonly " : "") + Display(method.ReturnType);

    private static string Parameters(IMethodSymbol method) => "(" + string.Join(", ", method.Parameters.Select(Parameter)) + ")";

    private static string Parameter(IParameterSymbol parameter)
    {
        var text = new StringBuilder();
        if (parameter.IsParams) text.Append("params ");
        text.Append(parameter.RefKind switch
        {
            RefKind.Ref => "ref ",
            RefKind.Out => "out ",
            RefKind.In => "in ",
            RefKind.RefReadOnlyParameter => "ref readonly ",
            _ => "",
        });
        text.Append(Display(parameter.Type)).Append(' ').Append(parameter.Name);
        if (parameter.HasExplicitDefaultValue) text.Append(" = ").Append(Literal(parameter.ExplicitDefaultValue, parameter.Type));
        return text.ToString();
    }

    /// <summary>A default or constant value as C# writes it: <c>null</c>, <c>default</c> for a value type, an enum member by name.</summary>
    private static string Literal(object? value, ITypeSymbol type)
    {
        if (value is null)
        {
            return type.IsReferenceType || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T || type is ITypeParameterSymbol { HasReferenceTypeConstraint: true } ? "null" : "default";
        }
        if (type.TypeKind == TypeKind.Enum || type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [{ TypeKind: TypeKind.Enum }] })
        {
            var enumType = type.TypeKind == TypeKind.Enum ? (INamedTypeSymbol)type : (INamedTypeSymbol)((INamedTypeSymbol)type).TypeArguments[0];
            var member = enumType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => f.HasConstantValue && Equals(f.ConstantValue, value));
            return member?.Name ?? $"({enumType.Name}){Convert.ToString(value, CultureInfo.InvariantCulture)}";
        }
        return value switch
        {
            string s => SymbolDisplay.FormatLiteral(s, quote: true),
            char c => SymbolDisplay.FormatLiteral(c, quote: true),
            bool b => b ? "true" : "false",
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };
    }

    private static readonly SymbolDisplayFormat BaseTypeFormat = TypeFormat.RemoveMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    /// A type as C# writes it, without namespaces. Tuples leave out the names of their elements, and a type parameter is written
    /// without the <c>?</c> of an unconstrained <c>T?</c>, which only says that it may hold the default value.
    /// <paramref name="nullable"/> false leaves out every nullable reference annotation, as in the base type of a declaration.
    /// </summary>
    private static string Display(ITypeSymbol type, bool nullable = true)
    {
        var mark = nullable && type.NullableAnnotation == NullableAnnotation.Annotated && type.IsReferenceType ? "?" : "";
        switch (type)
        {
            case ITypeParameterSymbol parameter:
                return parameter.Name + (parameter.HasReferenceTypeConstraint ? mark : "");
            case IArrayTypeSymbol array:
                return Display(array.ElementType, nullable) + "[" + new string(',', array.Rank - 1) + "]" + mark;
            case INamedTypeSymbol { IsTupleType: true } tuple:
                return "(" + string.Join(", ", tuple.TupleElements.Select(e => Display(e.Type, nullable))) + ")" + mark;
            case INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } wrapper:
                return Display(wrapper.TypeArguments[0], nullable) + "?";
            case INamedTypeSymbol { IsGenericType: true } generic:
                var name = generic.ContainingType is { } outer ? Display(outer, nullable: false) + "." + generic.Name : generic.Name;
                return name + "<" + string.Join(", ", generic.TypeArguments.Select(t => Display(t, nullable))) + ">" + mark;
            default:
                return type.ToDisplayString(nullable ? TypeFormat : BaseTypeFormat);
        }
    }

    /// <summary>The summary of a symbol, followed by the message of its <c>[Obsolete]</c> attribute when the summary does not say it.</summary>
    private static string Describe(ISymbol symbol, DocStore docs)
    {
        var summary = docs.Summary(symbol);
        if (symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute") is { } obsolete
            && !summary.Contains("obsolete", StringComparison.OrdinalIgnoreCase))
        {
            var message = obsolete.ConstructorArguments.FirstOrDefault().Value as string;
            var note = string.IsNullOrWhiteSpace(message) ? "Obsolete." : $"Obsolete: {message.Trim()}";
            summary = summary.Length == 0 ? note : $"{summary} {note}";
        }
        return summary;
    }

    private static string Table(string[] headers, IEnumerable<string[]> rows)
    {
        var lines = rows.Select(r => "| " + string.Join(" | ", r.Select(Cell)) + " |").ToList();
        if (lines.Count == 0) return "";
        return "| " + string.Join(" | ", headers) + " |\n| " + string.Join(" | ", headers.Select(_ => ":---")) + " |\n" + string.Join("\n", lines);
    }

    private static string Cell(string text) => text.Replace("|", "\\|", StringComparison.Ordinal);

    private static string Code(string text) => text.Contains('`') ? $"`` {text} ``" : $"`{text}`";
}
