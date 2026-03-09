using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Collectors;

internal static class SyntaxInfoCollector {
    public static void Collect(SyntaxNode root, CodeFileAnalysisResult fileResult) {
        CollectUsingDirectives(root, fileResult);
        CollectNamespaces(root, fileResult);
    }

    private static void CollectUsingDirectives(SyntaxNode root, CodeFileAnalysisResult fileResult) {
        foreach (var usingDirective in root.DescendantNodes().OfType<UsingDirectiveSyntax>()) {
            var ns = usingDirective.Name?.ToString();
            if (!string.IsNullOrWhiteSpace(ns)) {
                fileResult.UsingDirectives.Add(ns);
            }
        }
    }

    private static void CollectNamespaces(SyntaxNode root, CodeFileAnalysisResult fileResult) {
        foreach (var namespaceDecl in root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()) {
            var ns = namespaceDecl.Name.ToString();
            if (!string.IsNullOrWhiteSpace(ns)) {
                fileResult.Namespaces.Add(ns);
            }
        }
    }
}