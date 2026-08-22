using CodeAtlas.Core.Analysis.Evaluators;
using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace CodeAtlas.Core.Tests.Analysis.Orchestration;

public sealed class DocumentAnalysisRunnerTests {
    [Fact]
    public async Task Analyze_CollectsSyntaxRelationshipsDependenciesDiRegistrationsAndRisk() {
        const string source = """
            using System.Collections.Generic;

            namespace Microsoft.Extensions.DependencyInjection {
                public interface IServiceCollection { }
                public static class ServiceCollectionExtensions {
                    public static IServiceCollection AddScoped<TService, TImplementation>(this IServiceCollection services) => services;
                }
            }

            namespace Sample {
                using Microsoft.Extensions.DependencyInjection;

                public interface ICustomService { }
                public class BaseService { }
                public sealed class Dependency { }
                public sealed class Service : BaseService, ICustomService {
                    private readonly Dependency dependency;
                    public List<Dependency> Dependencies { get; } = new();
                    public Service(Dependency dependency) { this.dependency = dependency; }
                    public Dependency Create(Dependency value) => new Dependency();
                }

                public static class Bootstrap {
                    public static void Configure(IServiceCollection services) {
                        var password = "risk-marker";
                        services.AddScoped<ICustomService, Service>();
                    }
                }
            }
            """;
        var root = CreateDirectory();
        try {
            using var workspace = new AdhocWorkspace();
            var projectId = ProjectId.CreateNewId();
            var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG", "TRACE"]);
            var projectInfo = ProjectInfo.Create(projectId, VersionStamp.Create(), "Sample", "Sample", LanguageNames.CSharp, filePath: Path.Combine(root, "Sample.csproj"), compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary), parseOptions: parseOptions, metadataReferences: CreateMetadataReferences());
            var project = workspace.AddProject(projectInfo);
            var documentId = DocumentId.CreateNewId(project.Id);
            var solution = workspace.CurrentSolution.AddDocument(documentId, "Services.cs", SourceText.From(source), filePath: Path.Combine(root, "Services.cs"));
            Assert.True(workspace.TryApplyChanges(solution));
            var document = workspace.CurrentSolution.GetDocument(documentId)!;
            var syntaxRoot = await document.GetSyntaxRootAsync();
            var semanticModel = await document.GetSemanticModelAsync();

            var result = new DocumentAnalysisRunner().Analyze(document, syntaxRoot!, semanticModel!, "Sample/Services.cs");

            Assert.Equal("Services.cs", result.FileName);
            Assert.Equal(source, result.SourceCode);
            Assert.Equal(LanguageVersion.Preview, result.CSharpLanguageVersion);
            Assert.Equal(["DEBUG", "TRACE"], result.PreprocessorSymbols.Order(StringComparer.Ordinal));
            Assert.Contains("System.Collections.Generic", result.UsingDirectives);
            Assert.Contains("Sample", result.Namespaces);
            Assert.Contains(result.InterfaceImplementations, relationship => relationship.InterfaceName == "Sample.ICustomService" && relationship.ImplementationName == "Service");
            Assert.Contains(result.Inheritances, relationship => relationship.BaseTypeName == "Sample.BaseService" && relationship.DerivedTypeName == "Service");
            Assert.Contains(result.ClassDependencies, dependency => dependency.ClassName == "Service" && dependency.DependencyTypeName == "Sample.Dependency");
            Assert.Contains(result.DiRegistrations, registration => registration.ServiceType == "Sample.ICustomService" && registration.ImplementationType == "Sample.Service");
            Assert.Contains(result.DiWrapperCandidates, candidate => candidate.MethodName == "Configure");
            Assert.True(result.RiskScore >= 20, $"RiskScore={result.RiskScore}; Reasons={string.Join(" | ", result.RiskReasons)}");
            Assert.Contains(result.RiskReasons, reason => reason.StartsWith("DI registration", StringComparison.Ordinal));
            Assert.Contains(result.RiskReasons, reason => reason.StartsWith("DI wrapper candidate", StringComparison.Ordinal));
            Assert.Contains(result.RiskReasons, reason => reason.StartsWith("Risk keywords", StringComparison.Ordinal));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void ChunkRiskEvaluator_CombinesFileRiskKindBranchAndExceptionSignals() {
        var file = new CodeFileAnalysisResult { RiskScore = 5 };

        Assert.Equal(13, ChunkRiskEvaluator.Evaluate(new CodeFileChunk { Kind = "Method", Content = "if (ready) throw error;" }, file));
        Assert.Equal(12, ChunkRiskEvaluator.Evaluate(new CodeFileChunk { Kind = "Constructor Class:Part", Content = "catch (Exception) { }" }, file));
        Assert.Equal(5, ChunkRiskEvaluator.Evaluate(new CodeFileChunk { Kind = "Namespace", Content = "public class Api { }" }, file));
    }

    private static MetadataReference[] CreateMetadataReferences() => [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(List<>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location)
    ];

    private static string CreateDirectory() {
        var path = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path) {
        if (Directory.Exists(path)) {
            Directory.Delete(path, true);
        }
    }
}
