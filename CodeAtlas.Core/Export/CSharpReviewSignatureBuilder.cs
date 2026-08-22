using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeAtlas.Core.Export;

internal static class CSharpReviewSignatureBuilder {
    public static bool IsValidTopLevelProgram(string sourceCode) {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        return !syntaxTree.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            && syntaxTree.GetRoot().DescendantNodes().OfType<GlobalStatementSyntax>().Any();
    }

    public static bool TryBuild(string sourceCode, out string signature) {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        if (syntaxTree.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)) {
            signature = "";
            return false;
        }

        var root = syntaxTree.GetRoot();
        var rewritten = new ImplementationOmittingRewriter().Visit(root);
        if (rewritten is null) {
            signature = "";
            return false;
        }

        var disabledText = rewritten.DescendantTrivia(descendIntoTrivia: true).Where(trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia));
        rewritten = rewritten.ReplaceTrivia(disabledText, static (_, _) => default);
        signature = rewritten.NormalizeWhitespace(indentation: "    ", eol: "\n").ToFullString();
        return !string.IsNullOrWhiteSpace(signature);
    }

    private sealed class ImplementationOmittingRewriter : CSharpSyntaxRewriter {
        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node) => HasImplementation(node.Body, node.ExpressionBody)
            ? node.WithBody(SyntaxFactory.Block()).WithExpressionBody(null).WithSemicolonToken(default)
            : node;

        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node) {
            var constructor = node.WithInitializer(null);
            return HasImplementation(constructor.Body, constructor.ExpressionBody)
                ? constructor.WithBody(SyntaxFactory.Block()).WithExpressionBody(null).WithSemicolonToken(default)
                : constructor;
        }

        public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node) => node.WithBody(SyntaxFactory.Block()).WithExpressionBody(null).WithSemicolonToken(default);

        public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node) => HasImplementation(node.Body, node.ExpressionBody)
            ? node.WithBody(SyntaxFactory.Block()).WithExpressionBody(null).WithSemicolonToken(default)
            : node;

        public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) => HasImplementation(node.Body, node.ExpressionBody)
            ? node.WithBody(SyntaxFactory.Block()).WithExpressionBody(null).WithSemicolonToken(default)
            : node;

        public override SyntaxNode? VisitPrimaryConstructorBaseType(PrimaryConstructorBaseTypeSyntax node) => SyntaxFactory.SimpleBaseType(node.Type).WithTriviaFrom(node);

        public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node) => HasImplementation(node.Body, node.ExpressionBody)
            ? node.WithBody(null).WithExpressionBody(null).WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
            : node;

        public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node) {
            var property = (PropertyDeclarationSyntax)base.VisitPropertyDeclaration(node)!;
            var hadInitializer = property.Initializer is not null;
            property = property.WithInitializer(null);
            if (property.ExpressionBody is null) {
                return hadInitializer ? property.WithSemicolonToken(default) : property;
            }

            var getter = SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
            return property.WithExpressionBody(null).WithSemicolonToken(default).WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.SingletonList(getter)));
        }

        public override SyntaxNode? VisitIndexerDeclaration(IndexerDeclarationSyntax node) {
            var indexer = (IndexerDeclarationSyntax)base.VisitIndexerDeclaration(node)!;
            if (indexer.ExpressionBody is null) {
                return indexer;
            }

            var getter = SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
            return indexer.WithExpressionBody(null).WithSemicolonToken(default).WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.SingletonList(getter)));
        }

        public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node) {
            if (node.Modifiers.Any(SyntaxKind.ConstKeyword)) {
                return node;
            }

            return node.WithDeclaration(node.Declaration.WithVariables(SyntaxFactory.SeparatedList(node.Declaration.Variables.Select(variable => variable.WithInitializer(null)))));
        }

        public override SyntaxNode? VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) => node.WithDeclaration(
            node.Declaration.WithVariables(SyntaxFactory.SeparatedList(node.Declaration.Variables.Select(variable => variable.WithInitializer(null)))));

        public override SyntaxNode? VisitGlobalStatement(GlobalStatementSyntax node) => null;

        private static bool HasImplementation(BlockSyntax? body, ArrowExpressionClauseSyntax? expressionBody) => body is not null || expressionBody is not null;
    }
}
