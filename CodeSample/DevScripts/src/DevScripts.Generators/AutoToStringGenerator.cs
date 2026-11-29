// ╔══════════════════════════════════════════════════════════╗
// ║  Source Generator: AutoToStringGenerator                ║
// ║  Generates ToString() methods for [AutoToString] types  ║
// ║  Theme: 9 — Compiler & Tooling                          ║
// ╚══════════════════════════════════════════════════════════╝
//
// This is an incremental source generator (IIncrementalGenerator)
// that finds classes decorated with [AutoToString] and generates
// a ToString() override listing all public properties.
//
// GOING DEEPER:
// Incremental generators (introduced in .NET 6) replaced the
// original ISourceGenerator API. The key difference: incremental
// generators use a pipeline model that caches intermediate results,
// so only changed files trigger regeneration. This makes them
// fast enough for real-time IDE feedback.
//
// The cache only works if every value in the pipeline compares by
// value. ImmutableArray<T> compares by reference, so the model wraps
// its arrays in EquatableArray<T> (bottom of this file). Production
// generators that key on an attribute should also prefer
// SyntaxProvider.ForAttributeWithMetadataName; this sample keeps
// CreateSyntaxProvider so both phases of the filter stay visible.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

namespace DevScripts.Generators;

/// <summary>
/// An incremental source generator that produces ToString() methods
/// for types decorated with <c>[AutoToString]</c>.
/// </summary>
[Generator]
public sealed class AutoToStringGenerator : IIncrementalGenerator
{
    /// <summary>
    /// The name of the attribute that triggers generation.
    /// </summary>
    private const string _attributeName = "AutoToString";
    private const string _attributeFullName = "DevScripts.Models.AutoToStringAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Step 1: Find all class/struct declarations with [AutoToString]
        var classDeclarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => IsCandidateType(node),
                transform: static (ctx, _) => GetTypeInfo(ctx))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!);

        // Step 2: Combine with compilation and generate
        context.RegisterSourceOutput(classDeclarations,
            static (spc, typeInfo) => GenerateToString(spc, typeInfo));
    }

    /// <summary>
    /// Quick syntactic check: is this a class/struct with any attribute?
    /// This runs on every keystroke so it must be fast.
    /// </summary>
    private static bool IsCandidateType(SyntaxNode node) =>
        node is TypeDeclarationSyntax typeDecl &&
        typeDecl.AttributeLists.Count > 0;

    /// <summary>
    /// Semantic check: does this type have the [AutoToString] attribute?
    /// This runs only for candidates, so it can be more thorough.
    /// </summary>
    private static TypeToGenerate? GetTypeInfo(GeneratorSyntaxContext context)
    {
        var typeDecl = (TypeDeclarationSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(typeDecl) as INamedTypeSymbol;

        if (symbol is null) return null;

        // Check for the AutoToString attribute
        var hasAttribute = symbol.GetAttributes()
            .Any(a => a.AttributeClass?.ToDisplayString() == _attributeFullName);

        if (!hasAttribute) return null;

        // Collect public properties
        var properties = symbol.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(p => p.DeclaredAccessibility == Accessibility.Public &&
                        !p.IsStatic &&
                        !p.IsIndexer)
            .Select(p => p.Name)
            .ToImmutableArray();

        // Collect containing type hierarchy for nested types
        var containingTypes = ImmutableArray.CreateBuilder<ContainingTypeInfo>();
        var containingType = symbol.ContainingType;
        while (containingType is not null)
        {
            containingTypes.Insert(0, new ContainingTypeInfo(
                containingType.Name,
                containingType.IsValueType,
                containingType.IsRecord,
                containingType.IsStatic));
            containingType = containingType.ContainingType;
        }

        return new TypeToGenerate(
            Namespace: symbol.ContainingNamespace?.ToDisplayString() ?? "",
            TypeName: symbol.Name,
            Properties: new EquatableArray<string>(properties),
            IsValueType: symbol.IsValueType,
            ContainingTypes: new EquatableArray<ContainingTypeInfo>(
                containingTypes.ToImmutable()));
    }

    /// <summary>
    /// Generates the ToString() method for a type.
    /// </summary>
    private static void GenerateToString(SourceProductionContext context, TypeToGenerate type)
    {
        var sb = new StringBuilder();

        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("// Generated by AutoToStringGenerator");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(type.Namespace))
        {
            sb.AppendLine($"namespace {type.Namespace};");
            sb.AppendLine();
        }

        var indent = "";

        // Open containing type wrappers for nested types
        foreach (var ct in type.ContainingTypes)
        {
            var ctKeyword = ct.IsValueType ? "struct" : "class";
            var ctStatic = ct.IsStatic ? "static " : "";
            sb.AppendLine($"{indent}{ctStatic}partial {ctKeyword} {ct.Name}");
            sb.AppendLine($"{indent}{{");
            indent += "    ";
        }

        var typeKeyword = type.IsValueType ? "struct" : "class";
        sb.AppendLine($"{indent}partial {typeKeyword} {type.TypeName}");
        sb.AppendLine($"{indent}{{");

        // Build the ToString interpolated string
        sb.Append($"{indent}    public override string ToString() => $\"{type.TypeName} {{{{ ");

        for (var i = 0; i < type.Properties.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append($"{type.Properties[i]} = {{{type.Properties[i]}}}");
        }

        sb.AppendLine(" }}\";");
        sb.AppendLine($"{indent}}}");

        // Close containing type wrappers
        for (var i = type.ContainingTypes.Length - 1; i >= 0; i--)
        {
            indent = new string(' ', i * 4);
            sb.AppendLine($"{indent}}}");
        }

        var fileName = type.ContainingTypes.Length > 0
            ? $"{string.Join(".", type.ContainingTypes.Select(ct => ct.Name))}.{type.TypeName}.g.cs"
            : $"{type.TypeName}.g.cs";

        context.AddSource(
            fileName,
            SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    /// <summary>
    /// Data about a type that needs ToString generation. Every member
    /// compares by value, so an unchanged type hits the pipeline cache.
    /// </summary>
    private sealed record TypeToGenerate(
        string Namespace,
        string TypeName,
        EquatableArray<string> Properties,
        bool IsValueType,
        EquatableArray<ContainingTypeInfo> ContainingTypes);

    /// <summary>Data about a containing type wrapper.</summary>
    private sealed record ContainingTypeInfo(
        string Name,
        bool IsValueType,
        bool IsRecord,
        bool IsStatic);
}

/// <summary>
/// An immutable array that compares element by element. ImmutableArray&lt;T&gt;
/// alone uses reference equality, which would defeat the generator cache.
/// </summary>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items;

    public EquatableArray(ImmutableArray<T> items) => _items = items;

    public int Length => _items.IsDefault ? 0 : _items.Length;

    public T this[int index] => _items[index];

    public bool Equals(EquatableArray<T> other)
    {
        if (Length != other.Length) return false;
        for (var i = 0; i < Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(_items[i], other._items[i])) return false;
        }
        return true;
    }

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        var hash = 17;
        for (var i = 0; i < Length; i++)
        {
            hash = unchecked(hash * 31 + EqualityComparer<T>.Default.GetHashCode(_items[i]!));
        }
        return hash;
    }

    public IEnumerator<T> GetEnumerator() =>
        ((IEnumerable<T>)(_items.IsDefault ? ImmutableArray<T>.Empty : _items)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
