using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SolutionAnalyzer.Core;
using SolutionAnalyzer.Infrastructure;
using SolutionAnalyzer.Models;

namespace SolutionAnalyzer.Analysis;

internal sealed class RoslynSolutionAnalyzer {
    private readonly Solution _solution;
    private readonly string _solutionPath;
    private readonly string _solutionDir;
    private readonly AnalyzerOptionsEx _options;
    private readonly GitIgnoreMatcher _gitIgnoreMatcher;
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

    public RoslynSolutionAnalyzer(Solution solution, string solutionPath, AnalyzerOptionsEx options) {
        _solution = solution;
        _solutionPath = solutionPath;
        _solutionDir = Path.GetDirectoryName(solutionPath)
            ?? throw new InvalidOperationException("ソリューションディレクトリを取得できません");
        _options = options;
        _gitIgnoreMatcher = GitIgnoreMatcher.Load(
            Path.Combine(_solutionDir, ".gitignore"),
            _solutionDir,
            options.UseGitIgnore);
    }

    public async Task<SolutionAnalysisResult> AnalyzeAsync() {
        var result = new SolutionAnalysisResult {
            SolutionName = Path.GetFileName(_solutionPath),
            SolutionPath = _solutionPath
        };

        if (ShouldIncludeFile(_solutionPath)) {
            result.SolutionLevelFiles.Add(CreateNonCodeFileResult(_solutionPath));
        }

        foreach (var project in _solution.Projects.OrderBy(p => p.Name)) {
            if (project.FilePath is null) {
                continue;
            }

            var projectPath = Path.GetFullPath(project.FilePath);
            if (!ShouldIncludeFile(projectPath)) {
                continue;
            }

            var projectResult = new ProjectAnalysisResult {
                ProjectName = project.Name,
                ProjectPath = projectPath,
                RelativeProjectPath = GetRelativePath(projectPath),
                LayerName = Layering.DetectLayer(project.Name, _options.LayerRules)
            };

            projectResult.NonCodeFiles.Add(CreateNonCodeFileResult(projectPath));

            foreach (var reference in project.ProjectReferences) {
                var referencedProject = _solution.GetProject(reference.ProjectId);
                if (referencedProject is not null) {
                    projectResult.ProjectReferences.Add(referencedProject.Name);
                }
            }

            foreach (var document in project.Documents.OrderBy(d => d.FilePath)) {
                if (document.FilePath is null) {
                    continue;
                }

                var filePath = Path.GetFullPath(document.FilePath);
                if (!ShouldIncludeFile(filePath)) {
                    continue;
                }

                var ext = Path.GetExtension(filePath);
                if (!_options.CodeExtensions.Contains(ext)) {
                    projectResult.NonCodeFiles.Add(CreateNonCodeFileResult(filePath));
                    continue;
                }

                var syntaxRoot = await document.GetSyntaxRootAsync();
                var semanticModel = await document.GetSemanticModelAsync();

                if (syntaxRoot is null || semanticModel is null) {
                    continue;
                }

                var fileResult = AnalyzeCodeDocument(document, syntaxRoot, semanticModel);
                projectResult.CodeFiles.Add(fileResult);

                foreach (var ns in fileResult.Namespaces) {
                    AddToMultiMap(projectResult.NamespaceMap, ns, fileResult.FileName);
                }

                foreach (var u in fileResult.UsingDirectives) {
                    projectResult.UsingCounts.TryGetValue(u, out var count);
                    projectResult.UsingCounts[u] = count + 1;
                }

                foreach (var impl in fileResult.InterfaceImplementations) {
                    AddToMultiMap(projectResult.InterfaceMap, impl.InterfaceName, impl.ImplementationName);
                }

                foreach (var inh in fileResult.Inheritances) {
                    AddToMultiMap(projectResult.InheritanceMap, inh.BaseTypeName, inh.DerivedTypeName);
                }

                foreach (var di in fileResult.DiRegistrations) {
                    projectResult.DiRegistrations.Add(di);
                }

                foreach (var wrapper in fileResult.DiWrapperCandidates) {
                    projectResult.DiWrapperCandidates.Add(wrapper);
                }

                foreach (var dep in fileResult.ClassDependencies) {
                    AddToMultiMap(projectResult.ClassDependencyMap, dep.ClassName, dep.DependencyTypeName);
                }

                foreach (var nsDep in GetNamespaceDependencies(fileResult)) {
                    AddToMultiMap(projectResult.NamespaceDependencyMap, nsDep.SourceNamespace, nsDep.TargetNamespace);
                }
            }

            foreach (var extraFile in EnumerateProjectLocalFiles(project.FilePath!)) {
                if (projectResult.ContainsFile(extraFile)) {
                    continue;
                }

                projectResult.NonCodeFiles.Add(CreateNonCodeFileResult(extraFile));
            }

            result.Projects.Add(projectResult);
        }

        result.DependencyViolations.AddRange(
            Layering.ValidateProjectDependencies(result.Projects, _options.LayerRules));

        return result;
    }

    private CodeFileAnalysisResult AnalyzeCodeDocument(Document document, SyntaxNode root, SemanticModel semanticModel) {
        var filePath = Path.GetFullPath(document.FilePath!);
        var fileResult = new CodeFileAnalysisResult {
            FilePath = filePath,
            RelativeFilePath = GetRelativePath(filePath),
            FileName = Path.GetFileName(filePath),
            SourceCode = File.ReadAllText(filePath)
        };

        foreach (var usingDirective in root.DescendantNodes().OfType<UsingDirectiveSyntax>()) {
            var ns = usingDirective.Name?.ToString();
            if (!string.IsNullOrWhiteSpace(ns)) {
                fileResult.UsingDirectives.Add(ns);
            }
        }

        foreach (var namespaceDecl in root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()) {
            var ns = namespaceDecl.Name.ToString();
            if (!string.IsNullOrWhiteSpace(ns)) {
                fileResult.Namespaces.Add(ns);
            }
        }

        foreach (var recordDecl in root.DescendantNodes().OfType<RecordDeclarationSyntax>()) {
            AnalyzeType(recordDecl, semanticModel, fileResult);
        }

        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>()) {
            AnalyzeDiRegistration(invocation, semanticModel, fileResult);
        }

        foreach (var classDecl in root.DescendantNodes().OfType<ClassDeclarationSyntax>()) {
            AnalyzeType(classDecl, semanticModel, fileResult);
            AnalyzeDiWrapperCandidate(classDecl, semanticModel, fileResult);
            AnalyzeClassDependencies(classDecl, semanticModel, fileResult);
        }

        foreach (var recordDecl in root.DescendantNodes().OfType<RecordDeclarationSyntax>()) {
            AnalyzeType(recordDecl, semanticModel, fileResult);
            AnalyzeClassDependencies(recordDecl, semanticModel, fileResult);
        }

        return fileResult;
    }

    private static void AnalyzeType(
        TypeDeclarationSyntax typeDecl,
        SemanticModel semanticModel,
        CodeFileAnalysisResult fileResult) {
        if (semanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol symbol) {
            return;
        }

        foreach (var iface in symbol.Interfaces) {
            if (ShouldIgnoreInterface(iface)) {
                continue;
            }

            fileResult.InterfaceImplementations.Add(new InterfaceImplementationInfo(
                iface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                symbol.Name));
        }

        var baseType = symbol.BaseType;
        if (baseType is not null && baseType.SpecialType != SpecialType.System_Object) {
            fileResult.Inheritances.Add(new InheritanceInfo(
                baseType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                symbol.Name));
        }
    }

    private void AnalyzeDiWrapperCandidate(ClassDeclarationSyntax classDecl, SemanticModel semanticModel, CodeFileAnalysisResult fileResult) {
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
                methodSymbol.ContainingType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) ?? "(global)",
                methodSymbol.Name,
                fileResult.FileName,
                line,
                method.Identifier.Text));
        }
    }

    private static void AnalyzeDiRegistration(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CodeFileAnalysisResult fileResult) {
        var symbolInfo = semanticModel.GetSymbolInfo(invocation);
        var methodSymbol = symbolInfo.Symbol as IMethodSymbol ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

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
            serviceType = methodSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        if (methodSymbol.TypeArguments.Length >= 2) {
            implementationType = methodSymbol.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        if (serviceType is null && invocation.ArgumentList.Arguments.Count >= 1) {
            serviceType = TryResolveTypeLikeArgument(invocation.ArgumentList.Arguments[0], semanticModel);
        }

        if (implementationType is null && invocation.ArgumentList.Arguments.Count >= 2) {
            implementationType = TryResolveTypeLikeArgument(invocation.ArgumentList.Arguments[1], semanticModel);
        }

        if ((methodName == "Add" || methodName.StartsWith("TryAdd", StringComparison.Ordinal)) &&
            invocation.ArgumentList.Arguments.Count >= 1) {
            var firstArg = invocation.ArgumentList.Arguments[0].Expression as InvocationExpressionSyntax;
            if (firstArg is not null) {
                var nestedSymbol = semanticModel.GetSymbolInfo(firstArg).Symbol as IMethodSymbol;
                if (nestedSymbol is not null) {
                    var nestedType = nestedSymbol.ContainingType?.ToDisplayString() ?? "";
                    if (nestedType.EndsWith("ServiceDescriptor", StringComparison.Ordinal)) {
                        kind += $" -> {nestedType}.{nestedSymbol.Name}";

                        if (nestedSymbol.TypeArguments.Length >= 1) {
                            serviceType ??= nestedSymbol.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                        }

                        if (nestedSymbol.TypeArguments.Length >= 2) {
                            implementationType ??= nestedSymbol.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                        }

                        if (serviceType is null && firstArg.ArgumentList.Arguments.Count >= 1) {
                            serviceType = TryResolveTypeLikeArgument(firstArg.ArgumentList.Arguments[0], semanticModel);
                        }

                        if (implementationType is null && firstArg.ArgumentList.Arguments.Count >= 2) {
                            implementationType = TryResolveTypeLikeArgument(firstArg.ArgumentList.Arguments[1], semanticModel);
                        }
                    }
                }
            }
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
            return model.GetTypeInfo(typeOfExpr.Type).Type?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                   ?? typeOfExpr.Type.ToString();
        }

        var typeInfo = model.GetTypeInfo(argument.Expression);
        if (typeInfo.Type is not null) {
            return typeInfo.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        return argument.Expression.ToString();
    }

    private IEnumerable<string> EnumerateProjectLocalFiles(string projectPath) {
        var projectDir = Path.GetDirectoryName(projectPath);
        if (projectDir is null || !Directory.Exists(projectDir)) {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(projectDir, "*", SearchOption.AllDirectories)) {
            var full = Path.GetFullPath(file);
            if (!ShouldIncludeFile(full)) {
                continue;
            }

            yield return full;
        }
    }

    private NonCodeFileAnalysisResult CreateNonCodeFileResult(string filePath) {
        var full = Path.GetFullPath(filePath);
        return new NonCodeFileAnalysisResult {
            FilePath = full,
            RelativeFilePath = GetRelativePath(full),
            FileName = Path.GetFileName(full),
            Content = File.ReadAllText(full)
        };
    }

    private bool ShouldIncludeFile(string filePath) {
        var full = Path.GetFullPath(filePath);
        var ext = Path.GetExtension(full);

        if (!_options.IncludeExtensions.Contains(ext)) {
            return false;
        }

        if (PathRules.IsExcludedDirectory(full, _options.ExcludeDirectories)) {
            return false;
        }

        if (PathRules.IsExcludedFilePattern(Path.GetFileName(full), _options.ExcludeFilePatterns)) {
            return false;
        }

        if (_gitIgnoreMatcher.IsIgnored(full)) {
            return false;
        }

        return true;
    }

    private static void AddToMultiMap(Dictionary<string, HashSet<string>> map, string key, string value) {
        if (!map.TryGetValue(key, out var set)) {
            set = new HashSet<string>(StringComparer.Ordinal);
            map[key] = set;
        }

        set.Add(value);
    }

    private string GetRelativePath(string path) => Path.GetRelativePath(_solutionDir, path);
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

    private static bool ShouldIgnoreInterface(INamedTypeSymbol iface) {
        var original = iface.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        // "global::System.IEquatable<T>" 形式になるので global:: を除去
        if (original.StartsWith("global::", StringComparison.Ordinal)) {
            original = original.Substring("global::".Length);
        }

        return IgnoredInterfaceDisplayNames.Contains(original);
    }
    private static void AnalyzeClassDependencies(TypeDeclarationSyntax typeDecl, SemanticModel semanticModel, CodeFileAnalysisResult fileResult) {
        if (semanticModel.GetDeclaredSymbol(typeDecl) is not INamedTypeSymbol typeSymbol) {
            return;
        }

        var className = typeSymbol.Name;
        var dependencies = new HashSet<string>(StringComparer.Ordinal);

        // フィールド型
        foreach (var field in typeDecl.DescendantNodes().OfType<FieldDeclarationSyntax>()) {
            var type = semanticModel.GetTypeInfo(field.Declaration.Type).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        // プロパティ型
        foreach (var prop in typeDecl.DescendantNodes().OfType<PropertyDeclarationSyntax>()) {
            var type = semanticModel.GetTypeInfo(prop.Type).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        // コンストラクタ引数
        foreach (var ctor in typeDecl.DescendantNodes().OfType<ConstructorDeclarationSyntax>()) {
            foreach (var param in ctor.ParameterList.Parameters) {
                var type = semanticModel.GetTypeInfo(param.Type!).Type;
                AddDependencyType(type, dependencies, typeSymbol);
            }
        }

        // メソッド引数・戻り値
        foreach (var method in typeDecl.DescendantNodes().OfType<MethodDeclarationSyntax>()) {
            var returnType = semanticModel.GetTypeInfo(method.ReturnType).Type;
            AddDependencyType(returnType, dependencies, typeSymbol);

            foreach (var param in method.ParameterList.Parameters) {
                var type = semanticModel.GetTypeInfo(param.Type!).Type;
                AddDependencyType(type, dependencies, typeSymbol);
            }
        }

        // new している型
        foreach (var creation in typeDecl.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()) {
            var type = semanticModel.GetTypeInfo(creation).Type;
            AddDependencyType(type, dependencies, typeSymbol);
        }

        foreach (var dep in dependencies.OrderBy(x => x)) {
            fileResult.ClassDependencies.Add(new ClassDependencyInfo(className, dep));
        }
    }
    private static void AddDependencyType(ITypeSymbol? typeSymbol, HashSet<string> dependencies, INamedTypeSymbol ownerType) {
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

        if (typeSymbol.ContainingNamespace?.ToDisplayString().StartsWith("System", StringComparison.Ordinal) == true) {
            // System系を全部落としたいならここで return
            // 今回は Task / CancellationToken など既知ノイズだけ除外し、それ以外は残す
        }

        dependencies.Add(display);

        if (typeSymbol is INamedTypeSymbol named && named.IsGenericType) {
            foreach (var arg in named.TypeArguments) {
                AddDependencyType(arg, dependencies, ownerType);
            }
        }
    }
    private sealed record NamespaceDependency(string SourceNamespace, string TargetNamespace);
    private static IEnumerable<NamespaceDependency> GetNamespaceDependencies(CodeFileAnalysisResult fileResult) {
        if (fileResult.Namespaces.Count == 0) {
            yield break;
        }

        foreach (var sourceNs in fileResult.Namespaces) {
            var targets = new HashSet<string>(StringComparer.Ordinal);

            // using を依存として扱う
            foreach (var u in fileResult.UsingDirectives) {
                if (string.IsNullOrWhiteSpace(u)) {
                    continue;
                }

                if (string.Equals(u, sourceNs, StringComparison.Ordinal)) {
                    continue;
                }

                targets.Add(u);
            }

            // クラス依存から namespace を逆算して依存として扱う
            foreach (var dep in fileResult.ClassDependencies) {
                var ns = TryGetNamespaceFromTypeName(dep.DependencyTypeName);
                if (string.IsNullOrWhiteSpace(ns)) {
                    continue;
                }

                if (string.Equals(ns, sourceNs, StringComparison.Ordinal)) {
                    continue;
                }

                targets.Add(ns);
            }

            foreach (var target in targets.OrderBy(x => x)) {
                yield return new NamespaceDependency(sourceNs, target);
            }
        }
    }
    private static string? TryGetNamespaceFromTypeName(string typeName) {
        if (string.IsNullOrWhiteSpace(typeName)) {
            return null;
        }

        // ジェネリック引数を落とす
        var normalized = typeName;
        var genericIndex = normalized.IndexOf('<');
        if (genericIndex >= 0) {
            normalized = normalized[..genericIndex];
        }

        var lastDot = normalized.LastIndexOf('.');
        if (lastDot <= 0) {
            return null;
        }

        return normalized[..lastDot];
    }
}