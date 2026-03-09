using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Collectors;

internal static class ClassDependencyCollector {
    private static readonly HashSet<string> IgnoredDependencyTypeNames = new(StringComparer.Ordinal)
    {
        "string",
        "bool",
        "byte",
        "char",
        "short",
        "int",
        "long",
        "float",
        "double",
        "decimal",
        "object",
        "void",
        "Task",
        "Task<T>",
        "ValueTask",
        "ValueTask<T>",
        "CancellationToken"
    };

    public static void Collect(
        SyntaxNode root,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        foreach (var classDecl in root.DescendantNodes().OfType<ClassDeclarationSyntax>()) {
            AnalyzeClassDependencies(classDecl, semanticModel, fileResult);
        }

        foreach (var recordDecl in root.DescendantNodes().OfType<RecordDeclarationSyntax>()) {
            AnalyzeClassDependencies(recordDecl, semanticModel, fileResult);
        }
    }

    private static void AnalyzeClassDependencies(
        TypeDeclarationSyntax typeDecl,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        if (semanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol typeSymbol) {
            return;
        }

        var className = typeSymbol.Name;
        var dependencies = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in typeDecl.DescendantNodes().OfType<FieldDeclarationSyntax>()) {
            var type = semanticModel.GetTypeInfo(field.Declaration.Type).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        foreach (var prop in typeDecl.DescendantNodes().OfType<PropertyDeclarationSyntax>()) {
            var type = semanticModel.GetTypeInfo(prop.Type).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        foreach (var ctor in typeDecl.DescendantNodes().OfType<ConstructorDeclarationSyntax>()) {
            foreach (var param in ctor.ParameterList.Parameters) {
                var type = semanticModel.GetTypeInfo(param.Type!).Type;
                AddDependencyType(type, dependencies, typeSymbol);
            }
        }

        foreach (var method in typeDecl.DescendantNodes().OfType<MethodDeclarationSyntax>()) {
            var returnType = semanticModel.GetTypeInfo(method.ReturnType).Type;
            AddDependencyType(returnType, dependencies, typeSymbol);

            foreach (var param in method.ParameterList.Parameters) {
                var type = semanticModel.GetTypeInfo(param.Type!).Type;
                AddDependencyType(type, dependencies, typeSymbol);
            }
        }

        foreach (var creation in typeDecl.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()) {
            var type = semanticModel.GetTypeInfo(creation).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        foreach (var dep in dependencies.OrderBy(x => x)) {
            fileResult.ClassDependencies.Add(new ClassDependencyInfo(className, dep));
        }
    }

    private static void AddDependencyType(
        ITypeSymbol? typeSymbol,
        HashSet<string> dependencies,
        INamedTypeSymbol ownerType) {
        if (typeSymbol is null) {
            return;
        }

        if (typeSymbol is IArrayTypeSymbol arrayType) {
            AddDependencyType(arrayType.ElementType, dependencies, ownerType);
            return;
        }

        var display = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "");
        if (string.IsNullOrWhiteSpace(display)) {
            return;
        }

        if (display == ownerType.Name) {
            return;
        }

        if (IgnoredDependencyTypeNames.Contains(display)) {
            return;
        }

        dependencies.Add(display);

        if (typeSymbol is INamedTypeSymbol named && named.IsGenericType) {
            foreach (var arg in named.TypeArguments) {
                AddDependencyType(arg, dependencies, ownerType);
            }
        }
    }
}