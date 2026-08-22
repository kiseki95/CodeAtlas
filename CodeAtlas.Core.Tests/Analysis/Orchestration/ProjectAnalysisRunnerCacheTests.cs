using CodeAtlas.Core.Analysis.Builders;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using System.Collections.Concurrent;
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
        var firstCache = new FileAnalysisCache(cacheDirectory, true);
        var firstRunner = new ProjectAnalysisRunner(project.Solution, options, fileService, firstAnalyzer, new ProjectAnalysisAggregator(), firstCache);

        var firstResult = await firstRunner.AnalyzeAsync(project);

        Assert.NotNull(firstResult);
        Assert.Equal(1, firstAnalyzer.CallCount);
        Assert.Equal(1, firstCache.Statistics.WriteCount);

        var secondCache = new FileAnalysisCache(cacheDirectory, true);
        var secondRunner = new ProjectAnalysisRunner(project.Solution, options, fileService, new FailingDocumentAnalyzer(), new ProjectAnalysisAggregator(), secondCache);
        var secondResult = await secondRunner.AnalyzeAsync(project);

        Assert.NotNull(secondResult);
        Assert.Single(secondResult.CodeFiles);
        Assert.Equal(1, secondCache.Statistics.HitCount);
        Assert.Equal(0, secondCache.Statistics.MissCount);
    }

    [Fact]
    public async Task AnalyzeAsync_ProcessesDocumentsWithinParallelLimitAndKeepsPathOrder() {
        var project = await CreateProjectAsync(4);
        var options = CreateOptions();
        var fileService = new FileInclusionService(_root, options, GitIgnoreMatcher.Load(Path.Combine(_root, ".gitignore"), _root, false));
        var analyzer = new ConcurrencyTrackingDocumentAnalyzer(expectedParallelism: 2);
        var cache = new FileAnalysisCache(Path.Combine(_root, "disabled-cache"), false);
        var runner = new ProjectAnalysisRunner(project.Solution, options, fileService, analyzer, new ProjectAnalysisAggregator(), cache);

        var result = await runner.AnalyzeAsync(project, maxDocumentParallelism: 2);

        Assert.NotNull(result);
        Assert.Equal(4, analyzer.CallCount);
        Assert.Equal(2, analyzer.MaxConcurrency);
        Assert.Equal("Beta.cs", analyzer.CompletionOrder.First());
        Assert.Equal(["Alpha.cs", "Beta.cs", "Middle.cs", "Zulu.cs"], result.CodeFiles.Select(file => file.FileName));
    }

    public void Dispose() {
        if (Directory.Exists(_root)) {
            Directory.Delete(_root, true);
        }
    }

    private async Task<Project> CreateProjectAsync(int documentCount = 1) {
        Directory.CreateDirectory(_root);
        var projectPath = Path.Combine(_root, "Sample.csproj");
        await File.WriteAllTextAsync(projectPath, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");

        var workspace = new AdhocWorkspace();
        var projectId = ProjectId.CreateNewId();
        var version = VersionStamp.Create();
        var compile = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
        var projectInfo = ProjectInfo.Create(projectId, version, "Sample", "Sample", LanguageNames.CSharp, filePath: projectPath, compilationOptions: compile, metadataReferences: references);
        var solution = workspace.CurrentSolution.AddProject(projectInfo);
        var fileNames = documentCount == 1 ? ["Sample.cs"] : new[] { "Zulu.cs", "Alpha.cs", "Middle.cs", "Beta.cs" };
        for (var index = 0; index < documentCount; index++) {
            var fileName = fileNames[index];
            var sourcePath = Path.Combine(_root, fileName);
            var source = $"namespace Sample; public sealed class Example{index} {{ }}";
            await File.WriteAllTextAsync(sourcePath, source);
            solution = solution.AddDocument(DocumentId.CreateNewId(projectId), fileName, SourceText.From(source), filePath: sourcePath);
        }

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
            var parseOptions = document.Project.ParseOptions as CSharpParseOptions ?? CSharpParseOptions.Default;
            var result = new CodeFileAnalysisResult {
                FilePath = Path.GetFullPath(document.FilePath!),
                RelativeFilePath = relativeFilePath,
                FileName = Path.GetFileName(document.FilePath!),
                SourceCode = root.ToFullString(),
                CSharpLanguageVersion = parseOptions.LanguageVersion
            };
            result.PreprocessorSymbols.UnionWith(parseOptions.PreprocessorSymbolNames);
            return result;
        }
    }

    private sealed class FailingDocumentAnalyzer : IDocumentAnalysisRunner {
        public CodeFileAnalysisResult Analyze(Document _, SyntaxNode __, SemanticModel ___, string ____) => throw new InvalidOperationException("Unchanged file was reanalyzed.");
    }

    private sealed class ConcurrencyTrackingDocumentAnalyzer(int expectedParallelism) : IDocumentAnalysisRunner {
        private readonly ManualResetEventSlim _betaCompleted = new(false);
        private readonly ManualResetEventSlim _parallelWorkStarted = new(false);
        private readonly ConcurrentQueue<string> _completionOrder = new();
        private int _activeCount;
        private int _callCount;
        private int _maxConcurrency;

        public int CallCount => Volatile.Read(ref _callCount);
        public IReadOnlyList<string> CompletionOrder => _completionOrder.ToArray();
        public int MaxConcurrency => Volatile.Read(ref _maxConcurrency);

        public CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath) {
            Interlocked.Increment(ref _callCount);
            var activeCount = Interlocked.Increment(ref _activeCount);
            UpdateMaximum(activeCount);
            if (activeCount >= expectedParallelism) {
                _parallelWorkStarted.Set();
            }

            try {
                if (!_parallelWorkStarted.Wait(TimeSpan.FromSeconds(10))) {
                    throw new TimeoutException("Parallel document analysis did not start within the expected time.");
                }
                if (document.Name == "Alpha.cs" && !_betaCompleted.Wait(TimeSpan.FromSeconds(10))) {
                    throw new TimeoutException("The coordinated document did not complete within the expected time.");
                }

                _completionOrder.Enqueue(document.Name);
                if (document.Name == "Beta.cs") {
                    _betaCompleted.Set();
                }

                return new CodeFileAnalysisResult {
                    FilePath = Path.GetFullPath(document.FilePath!),
                    RelativeFilePath = relativeFilePath,
                    FileName = Path.GetFileName(document.FilePath!),
                    SourceCode = root.ToFullString()
                };
            } finally {
                Interlocked.Decrement(ref _activeCount);
            }
        }

        private void UpdateMaximum(int candidate) {
            while (true) {
                var current = Volatile.Read(ref _maxConcurrency);
                if (candidate <= current || Interlocked.CompareExchange(ref _maxConcurrency, candidate, current) == current) {
                    return;
                }
            }
        }
    }
}
