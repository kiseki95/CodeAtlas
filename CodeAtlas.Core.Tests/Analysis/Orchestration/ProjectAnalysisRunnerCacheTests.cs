using CodeAtlas.Core.Analysis.Builders;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace CodeAtlas.Core.Tests.Analysis.Orchestration;

public sealed class ProjectAnalysisRunnerCacheTests : IDisposable {
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task AnalyzeAsync_OnSecondRun_SkipsDocumentAnalyzerForUnchangedFile() {
        var project = await CreateProjectAsync();
        var options = CreateOptions();
        var fileService = new FileInclusionService(_root, options, GitIgnoreMatcher.Load(Path.Combine(_root, ".gitignore"), _root, false));
        var cacheDirectory = Path.Combine(_root, "analysis-cache");
        var firstAnalyzer = new CountingDocumentAnalyzer();
        var firstCache = new FileAnalysisCache(cacheDirectory, options.MaxCharsPerChunk, true);
        var firstRunner = new ProjectAnalysisRunner(project.Solution, options, fileService, firstAnalyzer, new ProjectAnalysisAggregator(), firstCache);

        var firstResult = await firstRunner.AnalyzeAsync(project);

        Assert.NotNull(firstResult);
        Assert.Equal(1, firstAnalyzer.CallCount);
        Assert.Equal(1, firstCache.Statistics.WriteCount);

        var secondCache = new FileAnalysisCache(cacheDirectory, options.MaxCharsPerChunk, true);
        var secondRunner = new ProjectAnalysisRunner(project.Solution, options, fileService, new FailingDocumentAnalyzer(), new ProjectAnalysisAggregator(), secondCache);
        var secondResult = await secondRunner.AnalyzeAsync(project);

        Assert.NotNull(secondResult);
        Assert.Single(secondResult.CodeFiles);
        Assert.Equal(1, secondCache.Statistics.HitCount);
        Assert.Equal(0, secondCache.Statistics.MissCount);
    }

    public void Dispose() {
        if (Directory.Exists(_root)) {
            Directory.Delete(_root, true);
        }
    }

    private async Task<Project> CreateProjectAsync() {
        Directory.CreateDirectory(_root);
        var projectPath = Path.Combine(_root, "Sample.csproj");
        var sourcePath = Path.Combine(_root, "Sample.cs");
        var source = "namespace Sample; public sealed class Example { }";
        await File.WriteAllTextAsync(projectPath, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");
        await File.WriteAllTextAsync(sourcePath, source);

        var workspace = new AdhocWorkspace();
        var projectId = ProjectId.CreateNewId();
        var version = VersionStamp.Create();
        var compile = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
        var projectInfo = ProjectInfo.Create(projectId, version, "Sample", "Sample", LanguageNames.CSharp, filePath: projectPath, compilationOptions: compile, metadataReferences: references);
        var solution = workspace.CurrentSolution.AddProject(projectInfo);
        solution = solution.AddDocument(DocumentId.CreateNewId(projectId), "Sample.cs", SourceText.From(source), filePath: sourcePath);
        return solution.GetProject(projectId)!;
    }

    private static AnalyzerOptions CreateOptions() {
        var options = new AnalyzerOptions { MaxCharsPerChunk = 120_000, UseGitIgnore = false };
        options.IncludeExtensions.UnionWith([".cs", ".csproj"]);
        options.CodeExtensions.Add(".cs");
        return options;
    }

    private sealed class CountingDocumentAnalyzer : IDocumentAnalysisRunner {
        public int CallCount { get; private set; }

        public CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath) {
            CallCount++;
            return new CodeFileAnalysisResult {
                FilePath = Path.GetFullPath(document.FilePath!),
                RelativeFilePath = relativeFilePath,
                FileName = Path.GetFileName(document.FilePath!),
                SourceCode = root.ToFullString()
            };
        }
    }

    private sealed class FailingDocumentAnalyzer : IDocumentAnalysisRunner {
        public CodeFileAnalysisResult Analyze(Document _, SyntaxNode __, SemanticModel ___, string ____) => throw new InvalidOperationException("Unchanged file was reanalyzed.");
    }
}
