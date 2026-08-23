using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Export;

public sealed class ReviewOptimizedMarkdownTests {
    [Fact]
    public void AnalyzerRunRequest_DefaultsToFullOutput() {
        var request = new AnalyzerRunRequest();

        Assert.Equal(MarkdownDetailMode.Full, request.OutputDetailMode);
    }

    [Fact]
    public void AnalyzerOptionsFactory_MapsReviewOptimizedMode() {
        var request = new AnalyzerRunRequest { OutputDetailMode = MarkdownDetailMode.ReviewOptimized, ReviewFullSourceRiskThreshold = 12 };

        var options = AnalyzerOptionsFactory.Create(request);

        Assert.Equal(MarkdownDetailMode.ReviewOptimized, options.OutputDetailMode);
        Assert.Equal(12, options.ReviewFullSourceRiskThreshold);
    }

    [Fact]
    public void Build_ReviewOptimizedLowRiskFile_EmitsSignatureWithoutImplementation() {
        const string source = "namespace Sample; public sealed class Api { public string Run(string value) { var FULL_BODY_MARKER = value; return FULL_BODY_MARKER; } public int Value => 42; }";
        var project = CreateProject(CreateCodeFile(source));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("Signature only; implementation omitted", markdown);
        Assert.Contains("Run(string value)", markdown);
        Assert.Contains("public int Value", markdown);
        Assert.DoesNotContain("FULL_BODY_MARKER", markdown);
        Assert.DoesNotContain("=> 42", markdown);
        Assert.DoesNotContain("Namespace Dependency Graph", markdown);
        Assert.DoesNotContain("コードファイル一覧", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedSignature_PreservesApiShapeAndRemovesImplementationExpressions() {
        const string source = """
            using System;
            namespace Sample;
            [Obsolete]
            public sealed class Api<T> : Base<T> where T : class, new() {
                public Api(string id) : base(Create(id)) { var CTOR_BODY_MARKER = id; }
                public async System.Threading.Tasks.Task<TResult> RunAsync<TResult>(T value, int count = 3) where TResult : class { var METHOD_BODY_MARKER = count; return default!; }
                public string Name { get { return "PROPERTY_BODY_MARKER"; } set { } } = "INITIALIZER_MARKER";
                public event EventHandler? Changed;
                private static string Create(string value) => value;
            }
            public sealed class Primary(string value) : Base(BuildBaseArgument(value)) { }
            """;
        var project = CreateProject(CreateCodeFile(source));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("[Obsolete]", markdown);
        Assert.Contains("class Api<T> : Base<T>", markdown);
        Assert.Contains("where T : class, new()", markdown);
        Assert.Contains("Api(string id)", markdown);
        Assert.Contains("RunAsync<TResult>(T value, int count = 3)", markdown);
        Assert.Contains("where TResult : class", markdown);
        Assert.Contains("event EventHandler? Changed", markdown);
        Assert.Contains("class Primary(string value) : Base", markdown);
        Assert.DoesNotContain("base(Create(id))", markdown);
        Assert.DoesNotContain("BuildBaseArgument(value)", markdown);
        Assert.DoesNotContain("CTOR_BODY_MARKER", markdown);
        Assert.DoesNotContain("METHOD_BODY_MARKER", markdown);
        Assert.DoesNotContain("PROPERTY_BODY_MARKER", markdown);
        Assert.DoesNotContain("INITIALIZER_MARKER", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedSignature_RemovesImplementationFromInactivePreprocessorBranches() {
        const string source = """
            namespace Sample;
            public sealed class Api {
            #if DEBUG
                public void Run() { var DISABLED_BRANCH_BODY_MARKER = "DO_NOT_EMIT"; }
            #else
                public void Run() { var ACTIVE_BRANCH_BODY_MARKER = 1; }
            #endif
            }
            """;
        var project = CreateProject(CreateCodeFile(source));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("void Run()", markdown);
        Assert.DoesNotContain("DISABLED_BRANCH_BODY_MARKER", markdown);
        Assert.DoesNotContain("DO_NOT_EMIT", markdown);
        Assert.DoesNotContain("ACTIVE_BRANCH_BODY_MARKER", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedHighRiskFile_KeepsFullMaskedSource() {
        const string source = "namespace Sample; public sealed class Risky { public void Run() { var password = \"TOP_SECRET_VALUE\"; var FULL_BODY_MARKER = password; } }";
        var file = CreateCodeFile(source, riskScore: 10);
        var project = CreateProject(file);

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("FULL_BODY_MARKER", markdown);
        Assert.Contains("<MASKED:PASSWORD>", markdown);
        Assert.DoesNotContain("TOP_SECRET_VALUE", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedDiFile_KeepsFullSourceBelowRiskThreshold() {
        const string source = "namespace Sample; public sealed class Services { public void Add() { var DI_BODY_MARKER = 1; } }";
        var file = CreateCodeFile(source);
        file.DiRegistrations.Add(new DiRegistrationInfo("Scoped", "IService", "Service", "Services.cs", 1, "AddScoped<IService, Service>()"));
        var project = CreateProject(file);

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("DI_BODY_MARKER", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedTopLevelProgram_KeepsExecutableStatements() {
        const string source = "using System; Console.WriteLine(\"TOP_LEVEL_MARKER\");";
        var project = CreateProject(CreateCodeFile(source));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("TOP_LEVEL_MARKER", markdown);
    }

    [Fact]
    public void Build_WhenChangedContentIsExported_ReferencesDiffWithoutDuplicatingBody() {
        const string source = "namespace Sample; public sealed class Changed { public void Run() { var CHANGED_BODY_MARKER = 1; } }";
        var file = CreateCodeFile(source);
        var project = CreateProject(file);
        var diff = CreateModifiedDiff(file.RelativeFilePath);

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(diff, true));

        Assert.Contains($"Full content is in {OutputLayout.GetRelativeDiffReviewDirectory()}/02_changed-content.md", markdown);
        Assert.DoesNotContain("CHANGED_BODY_MARKER", markdown);
    }

    [Fact]
    public void Build_WhenChangedContentIsNotExported_KeepsChangedBody() {
        const string source = "namespace Sample; public sealed class Changed { public void Run() { var CHANGED_BODY_MARKER = 1; } }";
        var file = CreateCodeFile(source);
        var project = CreateProject(file);
        var diff = CreateModifiedDiff(file.RelativeFilePath);

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(diff, false));

        Assert.Contains("CHANGED_BODY_MARKER", markdown);
    }

    [Fact]
    public void Export_ReviewOptimizedChangedFile_WritesBodyOnceAcrossReviewPackage() {
        const string source = "namespace Sample; public sealed class Changed { public void Run() { var UNIQUE_CHANGED_BODY_MARKER = 1; } }";
        var file = CreateCodeFile(source);
        var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
        result.Projects.Add(CreateProject(file));
        var diff = CreateModifiedDiff(file.RelativeFilePath);
        var options = CreateOptions(MarkdownDetailMode.ReviewOptimized);
        var outputDirectory = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

        try {
            var projectPaths = MarkdownExporter.Export(result, outputDirectory, options, ReviewExportContext.Create(diff, true));
            var diffPaths = SnapshotDiffReviewExporter.Export(result, diff, outputDirectory, options);
            var combined = string.Join("\n", projectPaths.Concat(diffPaths).Select(File.ReadAllText));

            Assert.Equal(1, CountOccurrences(combined, "UNIQUE_CHANGED_BODY_MARKER"));
        } finally {
            if (Directory.Exists(outputDirectory)) {
                Directory.Delete(outputDirectory, true);
            }
        }
    }

    [Fact]
    public void Build_MalformedLowRiskSource_UsesSafeSummary() {
        const string source = "public class Broken { void Run( { var password = \"DO_NOT_LEAK\"; }";
        var project = CreateProject(CreateCodeFile(source));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), ReviewExportContext.Create(null, false));

        Assert.Contains("Summary only", markdown);
        Assert.DoesNotContain("DO_NOT_LEAK", markdown);
    }

    [Fact]
    public void Build_ReviewOptimizedLongLowRiskFile_IsLessThanHalfOfFullOutput() {
        var body = string.Join(" ", Enumerable.Range(0, 300).Select(index => $"var value{index} = {index};"));
        var source = $"namespace Sample; public sealed class Large {{ public void Run() {{ {body} }} }}";
        var project = CreateProject(CreateCodeFile(source));
        var context = ReviewExportContext.Create(null, false);

        var full = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.Full), context);
        var optimized = ProjectMarkdownBuilder.Build(project, CreateOptions(MarkdownDetailMode.ReviewOptimized), context);

        Assert.Contains("value299", full);
        Assert.True(optimized.Length < full.Length / 2, $"Full={full.Length}, Optimized={optimized.Length}");
    }

    [Fact]
    public void Export_ReviewOptimized_WritesReviewRequirementsOnceAndOmitsSolutionGraph() {
        var outputDirectory = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        try {
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
            result.Projects.Add(CreateProject(CreateCodeFile("namespace Sample; public sealed class Api { public void Run() { } }")));
            var options = CreateOptions(MarkdownDetailMode.ReviewOptimized);
            options.AdditionalReviewRequirements = "UNIQUE_REVIEW_REQUIREMENT";

            var paths = MarkdownExporter.Export(result, outputDirectory, options, ReviewExportContext.Create(null, false));
            var combined = string.Join("\n", paths.Select(File.ReadAllText));

            Assert.DoesNotContain(paths, path => Path.GetFileName(path) == "00_solution-dependency-graph.md");
            Assert.Equal(1, CountOccurrences(combined, "UNIQUE_REVIEW_REQUIREMENT"));
            Assert.True(MarkdownExporter.IsOutputConfigurationCurrent(outputDirectory, options));

            var changedThreshold = CreateOptions(MarkdownDetailMode.ReviewOptimized);
            changedThreshold.ReviewFullSourceRiskThreshold = 11;
            changedThreshold.AdditionalReviewRequirements = options.AdditionalReviewRequirements;
            Assert.False(MarkdownExporter.IsOutputConfigurationCurrent(outputDirectory, changedThreshold));

            var changedRequirements = CreateOptions(MarkdownDetailMode.ReviewOptimized);
            changedRequirements.AdditionalReviewRequirements = "CHANGED_REVIEW_REQUIREMENT";
            Assert.False(MarkdownExporter.IsOutputConfigurationCurrent(outputDirectory, changedRequirements));

            var fullOptions = CreateOptions(MarkdownDetailMode.Full);
            MarkdownExporter.Export(result, outputDirectory, fullOptions, ReviewExportContext.Create(null, false));

            Assert.True(MarkdownExporter.IsOutputConfigurationCurrent(outputDirectory, fullOptions));
            Assert.False(MarkdownExporter.IsOutputConfigurationCurrent(outputDirectory, options));
        } finally {
            if (Directory.Exists(outputDirectory)) {
                Directory.Delete(outputDirectory, true);
            }
        }
    }

    private static AnalyzerOptions CreateOptions(MarkdownDetailMode mode) => new() { OutputDetailMode = mode, ReviewFullSourceRiskThreshold = 10, MaskSecrets = true, MaxCharsPerChunk = 120_000 };

    private static ProjectAnalysisResult CreateProject(CodeFileAnalysisResult file) {
        var project = new ProjectAnalysisResult { ProjectName = "Sample", RelativeProjectPath = "Sample/Sample.csproj" };
        project.CodeFiles.Add(file);
        return project;
    }

    private static CodeFileAnalysisResult CreateCodeFile(string source, int riskScore = 0) => new() {
        FilePath = Path.GetFullPath("Sample.cs"),
        RelativeFilePath = "Sample/Sample.cs",
        FileName = "Sample.cs",
        SourceCode = source,
        RiskScore = riskScore
    };

    private static SnapshotDiffResult CreateModifiedDiff(string relativePath) {
        var diff = new SnapshotDiffResult { BaselineSnapshot = new CodeAtlasSnapshot(), CurrentSnapshot = new CodeAtlasSnapshot() };
        diff.Files.Add(new SnapshotDiffFile { ProjectName = "Sample", RelativePath = relativePath, ChangeKind = SnapshotChangeKind.Modified, ExistsInCurrentSource = true });
        return diff;
    }

    private static int CountOccurrences(string value, string search) {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(search, index, StringComparison.Ordinal)) >= 0) {
            count++;
            index += search.Length;
        }
        return count;
    }
}
