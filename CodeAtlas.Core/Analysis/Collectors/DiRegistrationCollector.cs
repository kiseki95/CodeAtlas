using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Collectors;

internal static class DiRegistrationCollector {
    public static void Collect(
        SyntaxNode root,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>()) {
            AnalyzeDiRegistration(invocation, semanticModel, fileResult);
        }

        foreach (var classDecl in root.DescendantNodes().OfType<ClassDeclarationSyntax>()) {
            AnalyzeDiWrapperCandidate(classDecl, semanticModel, fileResult);
        }
    }

    private static void AnalyzeDiWrapperCandidate(
        ClassDeclarationSyntax classDecl,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        foreach (var method in classDecl.DescendantNodes().OfType<MethodDeclarationSyntax>()) {
            if (semanticModel.GetDeclaredSymbol(method) is not IMethodSymbol methodSymbol) {
                continue;
            }

            var hasServiceCollectionParam = methodSymbol.Parameters.Any(p =>
                p.Type.ToDisplayString() is "Microsoft.Extensions.DependencyInjection.IServiceCollection" or "IServiceCollection");

            if (!hasServiceCollectionParam) {
                continue;
            }

            var containsDiCall = method.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(inv => {
                if (semanticModel.GetSymbolInfo(inv).Symbol is not IMethodSymbol symbol) {
                    return false;
                }

                return IsDiMethod(symbol.Name, symbol.ContainingType?.ToDisplayString() ?? "");
            });

            if (!containsDiCall) {
                continue;
            }

            var line = method.SyntaxTree.GetLineSpan(method.Identifier.Span).StartLinePosition.Line + 1;
            fileResult.DiWrapperCandidates.Add(new DiWrapperCandidateInfo(
                methodSymbol.ContainingType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "") ?? "(global)",
                methodSymbol.Name,
                fileResult.FileName,
                line,
                method.Identifier.Text));
        }
    }

    private static void AnalyzeDiRegistration(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        var symbolInfo = semanticModel.GetSymbolInfo(invocation);
        var methodSymbol = symbolInfo.Symbol as IMethodSymbol
                           ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

        if (methodSymbol is null) {
            return;
        }

        var methodName = methodSymbol.Name;
        var containingType = methodSymbol.ContainingType?.ToDisplayString() ?? "";

        if (!IsDiMethod(methodName, containingType)) {
            return;
        }

        var line = invocation.SyntaxTree.GetLineSpan(invocation.Span).StartLinePosition.Line + 1;
        var raw = invocation.ToString();

        string? serviceType = null;
        string? implementationType = null;
        var kind = $"{containingType}.{methodName}";

        if (methodSymbol.TypeArguments.Length >= 1) {
            serviceType = methodSymbol.TypeArguments[0]
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .Replace("global::", "");
        }

        if (methodSymbol.TypeArguments.Length >= 2) {
            implementationType = methodSymbol.TypeArguments[1]
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .Replace("global::", "");
        }

        if (serviceType is null && invocation.ArgumentList.Arguments.Count >= 1) {
            serviceType = TryResolveTypeLikeArgument(invocation.ArgumentList.Arguments[0], semanticModel);
        }

        if (implementationType is null && invocation.ArgumentList.Arguments.Count >= 2) {
            implementationType = TryResolveTypeLikeArgument(invocation.ArgumentList.Arguments[1], semanticModel);
        }

        fileResult.DiRegistrations.Add(new DiRegistrationInfo(
            kind,
            serviceType ?? "(unknown)",
            implementationType,
            fileResult.FileName,
            line,
            raw));
    }

    private static bool IsDiMethod(string methodName, string containingType) {
        if (containingType.Contains("Microsoft.Extensions.DependencyInjection", StringComparison.Ordinal)) {
            return methodName is
                "AddSingleton" or "AddScoped" or "AddTransient" or
                "TryAddSingleton" or "TryAddScoped" or "TryAddTransient" or
                "Add" or
                "Singleton" or "Scoped" or "Transient";
        }

        if (containingType.Contains("Unity", StringComparison.Ordinal)) {
            return methodName is "RegisterType" or "RegisterInstance";
        }

        return false;
    }

    private static string? TryResolveTypeLikeArgument(ArgumentSyntax argument, SemanticModel model) {
        if (argument.Expression is TypeOfExpressionSyntax typeOfExpr) {
            return model.GetTypeInfo(typeOfExpr.Type).Type?
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .Replace("global::", "")
                   ?? typeOfExpr.Type.ToString();
        }

        var typeInfo = model.GetTypeInfo(argument.Expression);
        if (typeInfo.Type is not null) {
            return typeInfo.Type
                .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .Replace("global::", "");
        }

        return argument.Expression.ToString();
    }
}