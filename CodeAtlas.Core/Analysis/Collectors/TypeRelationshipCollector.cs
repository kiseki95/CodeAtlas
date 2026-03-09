using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Collectors;

internal static class TypeRelationshipCollector {
    private static readonly HashSet<string> IgnoredInterfaceDisplayNames = new(StringComparer.Ordinal)
    {
        "System.IEquatable<T>",
        "System.Collections.IEnumerable",
        "System.Collections.IAsyncEnumerable<T>",
        "System.Collections.Generic.IEnumerable<T>",
        "System.Collections.Generic.IReadOnlyCollection<T>",
        "System.Collections.Generic.IReadOnlyList<T>",
        "System.Runtime.Serialization.ISerializable"
    };

    public static void Collect(SyntaxNode root, SemanticModel semanticModel, CodeFileAnalysisResult fileResult) {
        foreach (var classDecl in root.DescendantNodes().OfType<ClassDeclarationSyntax>()) {
            AnalyzeType(classDecl, semanticModel, fileResult);
        }

        foreach (var recordDecl in root.DescendantNodes().OfType<RecordDeclarationSyntax>()) {
            AnalyzeType(recordDecl, semanticModel, fileResult);
        }
    }

    private static void AnalyzeType(TypeDeclarationSyntax typeDecl, SemanticModel semanticModel, CodeFileAnalysisResult fileResult) {
        if (semanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol symbol) {
            return;
        }

        foreach (var iface in symbol.Interfaces) {
            if (ShouldIgnoreInterface(iface)) {
                continue;
            }

            fileResult.InterfaceImplementations.Add(new InterfaceImplementationInfo(
                iface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", ""),
                symbol.Name));
        }

        var baseType = symbol.BaseType;
        if (baseType is not null && baseType.SpecialType != SpecialType.System_Object) {
            fileResult.Inheritances.Add(new InheritanceInfo(
                baseType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", ""),
                symbol.Name));
        }
    }

    private static bool ShouldIgnoreInterface(INamedTypeSymbol iface) {
        var original = iface.OriginalDefinition
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Replace("global::", "");

        return IgnoredInterfaceDisplayNames.Contains(original);
    }
}