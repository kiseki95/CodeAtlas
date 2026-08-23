using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Tests.Export;

public sealed class MarkdownStructureTests {
    [Fact]
    public void ProjectBuild_Full_OmitsEmptySectionsAndDuplicateFileLists() {
        var project = CreateProject();
        project.CodeFiles.Add(CreateCodeFile());
        project.NonCodeFiles.Add(new NonCodeFileAnalysisResult {
            FilePath = Path.GetFullPath("appsettings.json"),
            RelativeFilePath = "Sample/appsettings.json",
            FileName = "appsettings.json",
            Content = "{}"
        });

        var markdown = ProjectMarkdownBuilder.Build(project, CreateFullOptions(), ReviewExportContext.Create(null, false));

        Assert.DoesNotContain("## Review Priority Top Files", markdown);
        Assert.DoesNotContain("## Namespace Dependency Graph", markdown);
        Assert.DoesNotContain("## ProjectReference", markdown);
        Assert.DoesNotContain("## Namespace マップ", markdown);
        Assert.DoesNotContain("## using 依存集計", markdown);
        Assert.DoesNotContain("## インターフェース実装マップ", markdown);
        Assert.DoesNotContain("## 継承マップ", markdown);
        Assert.DoesNotContain("## Namespace 依存マップ", markdown);
        Assert.DoesNotContain("## クラス依存マップ", markdown);
        Assert.DoesNotContain("## DI 登録候補", markdown);
        Assert.DoesNotContain("## 独自DIラッパー候補", markdown);
        Assert.DoesNotContain("## コードファイル一覧", markdown);
        Assert.DoesNotContain("## 補助ファイル一覧", markdown);
        Assert.DoesNotContain("_(なし)_", markdown);
        Assert.Equal(2, CountOccurrences(markdown, "## File:"));
    }

    [Fact]
    public void ProjectBuild_Full_RetainsSectionsThatContainData() {
        var project = CreateProject();
        var codeFile = CreateCodeFile(riskScore: 4);
        codeFile.RiskReasons.Add("Public API change");
        project.CodeFiles.Add(codeFile);
        project.ProjectReferences.Add("Dependency");
        project.NamespaceMap["Sample"] = ["Sample.cs"];
        project.NamespaceDependencyMap["Sample"] = ["Dependency"];
        project.UsingCounts["System"] = 1;
        project.DiRegistrations.Add(new DiRegistrationInfo("Scoped", "IService", "Service", "Sample.cs", 1, "AddScoped<IService, Service>()"));

        var markdown = ProjectMarkdownBuilder.Build(project, CreateFullOptions(), ReviewExportContext.Create(null, false));

        Assert.Contains("## Review Priority Top Files", markdown);
        Assert.Contains("## Namespace Dependency Graph", markdown);
        Assert.Contains("## ProjectReference", markdown);
        Assert.Contains("## Namespace マップ", markdown);
        Assert.Contains("## using 依存集計", markdown);
        Assert.Contains("## Namespace 依存マップ", markdown);
        Assert.Contains("## DI 登録候補", markdown);
        Assert.DoesNotContain("## コードファイル一覧", markdown);
        Assert.DoesNotContain("## 補助ファイル一覧", markdown);
    }

    [Fact]
    public void MarkdownExport_ProjectWithoutReferences_OmitsEmptyOverviewSectionsAndSolutionGraph() {
        var outputDirectory = CreateOutputDirectory();
        try {
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
            result.Projects.Add(CreateProject());

            var paths = MarkdownExporter.Export(result, outputDirectory, CreateFullOptions(), ReviewExportContext.Create(null, false));
            var overview = File.ReadAllText(paths.Single(path => Path.GetFileName(path) == "00_solution-overview.md"));

            Assert.Contains("## プロジェクト一覧", overview);
            Assert.DoesNotContain("## プロジェクト依存", overview);
            Assert.DoesNotContain("## 依存方向違反", overview);
            Assert.DoesNotContain(paths, path => Path.GetFileName(path) == "00_solution-dependency-graph.md");
        } finally {
            DeleteOutputDirectory(outputDirectory);
        }
    }

    [Fact]
    public async Task MarkdownExportAsync_UsesStableProjectOrderWhenWritesRunInParallel() {
        var outputDirectory = CreateOutputDirectory();
        try {
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
            result.Projects.Add(CreateProject("Zulu"));
            result.Projects.Add(CreateProject("Alpha"));
            result.Projects.Add(CreateProject("Äther"));
            var options = CreateReviewOptions();
            options.MaxDegreeOfParallelism = 4;
            var reviewContext = ReviewExportContext.Create(null, false);
            var expectedByProject = result.Projects.ToDictionary(project => project.ProjectName, project => ProjectMarkdownBuilder.Build(project, options, reviewContext), StringComparer.Ordinal);

            var paths = await MarkdownExporter.ExportAsync(result, outputDirectory, options, reviewContext);

            Assert.Equal(["00_solution-overview.md", "01_Alpha.md", "02_Zulu.md", "03_Äther.md"], paths.Select(Path.GetFileName));
            Assert.StartsWith("# Alpha", await File.ReadAllTextAsync(paths[1]), StringComparison.Ordinal);
            Assert.StartsWith("# Zulu", await File.ReadAllTextAsync(paths[2]), StringComparison.Ordinal);
            Assert.StartsWith("# Äther", await File.ReadAllTextAsync(paths[3]), StringComparison.Ordinal);
            Assert.Equal(expectedByProject["Alpha"], await File.ReadAllTextAsync(paths[1]));
            Assert.Equal(expectedByProject["Zulu"], await File.ReadAllTextAsync(paths[2]));
            Assert.Equal(expectedByProject["Äther"], await File.ReadAllTextAsync(paths[3]));
        } finally {
            DeleteOutputDirectory(outputDirectory);
        }
    }

    [Fact]
    public async Task MarkdownExportAsync_WhenCanceled_PreservesPreviousOutputAndRemovesStagingFiles() {
        var outputDirectory = CreateOutputDirectory();
        try {
            var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputDirectory);
            Directory.CreateDirectory(markdownDirectory);
            var previousPath = Path.Combine(markdownDirectory, "previous.md");
            await File.WriteAllTextAsync(previousPath, "previous output");
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
            result.Projects.Add(CreateProject());
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            Task<IReadOnlyList<string>> ExportAsync() => MarkdownExporter.ExportAsync(result, outputDirectory, CreateReviewOptions(), ReviewExportContext.Create(null, false), cancellation.Token);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(ExportAsync);

            Assert.Equal("previous output", await File.ReadAllTextAsync(previousPath));
            Assert.Empty(Directory.EnumerateDirectories(OutputLayout.GetReviewDirectory(outputDirectory), $".{OutputLayout.MarkdownDirectoryName}.staging-*", SearchOption.TopDirectoryOnly));
        } finally {
            DeleteOutputDirectory(outputDirectory);
        }
    }

    [Fact]
    public void SnapshotDiffExport_OmitsChangeKindSectionsWithoutFiles() {
        var outputDirectory = CreateOutputDirectory();
        try {
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = "Sample.sln" };
            var project = CreateProject();
            var codeFile = CreateCodeFile();
            project.CodeFiles.Add(codeFile);
            var nonCodeFile = new NonCodeFileAnalysisResult {
                FilePath = Path.GetFullPath("appsettings.json"),
                RelativeFilePath = "Sample/appsettings.json",
                FileName = "appsettings.json",
                Content = "{}"
            };
            project.NonCodeFiles.Add(nonCodeFile);
            result.Projects.Add(project);
            var diff = new SnapshotDiffResult { BaselineSnapshot = new CodeAtlasSnapshot(), CurrentSnapshot = new CodeAtlasSnapshot() };
            diff.Files.Add(new SnapshotDiffFile {
                ProjectName = project.ProjectName,
                RelativePath = codeFile.RelativeFilePath,
                ChangeKind = SnapshotChangeKind.Modified,
                ExistsInCurrentSource = true
            });
            diff.Files.Add(new SnapshotDiffFile {
                ProjectName = project.ProjectName,
                RelativePath = nonCodeFile.RelativeFilePath,
                ChangeKind = SnapshotChangeKind.Modified,
                ExistsInCurrentSource = true
            });

            var options = CreateFullOptions();
            var expectedChangedContent = SnapshotChangedContentBuilder.Build(result, diff, options);
            var paths = SnapshotDiffReviewExporter.Export(result, diff, outputDirectory, options);
            var changedFiles = File.ReadAllText(paths.Single(path => Path.GetFileName(path) == "01_changed-files.md"));
            var changedContent = File.ReadAllText(paths.Single(path => Path.GetFileName(path) == "02_changed-content.md"));

            Assert.Equal(["00_snapshot-diff-overview.md", "01_changed-files.md", "02_changed-content.md", "03_diff-review-prompt.md"], paths.Select(Path.GetFileName));
            Assert.Contains("## Modified", changedFiles);
            Assert.DoesNotContain("## Added", changedFiles);
            Assert.DoesNotContain("## Deleted", changedFiles);
            Assert.DoesNotContain("_(none)_", changedFiles);
            Assert.Equal(1, CountOccurrences(changedContent, "## Project: Sample"));
            Assert.Equal(2, CountOccurrences(changedContent, "### File:"));
            Assert.Equal(expectedChangedContent, changedContent);
        } finally {
            DeleteOutputDirectory(outputDirectory);
        }
    }

    private static AnalyzerOptions CreateFullOptions() => new() { OutputDetailMode = MarkdownDetailMode.Full, MaskSecrets = true, MaxCharsPerChunk = 120_000 };

    private static AnalyzerOptions CreateReviewOptions() => new() { OutputDetailMode = MarkdownDetailMode.ReviewOptimized, MaskSecrets = true, MaxCharsPerChunk = 120_000 };

    private static ProjectAnalysisResult CreateProject(string projectName = "Sample") => new() { ProjectName = projectName, RelativeProjectPath = $"{projectName}/{projectName}.csproj" };

    private static CodeFileAnalysisResult CreateCodeFile(int riskScore = 0) => new() {
        FilePath = Path.GetFullPath("Sample.cs"),
        RelativeFilePath = "Sample/Sample.cs",
        FileName = "Sample.cs",
        SourceCode = "namespace Sample; public sealed class Api { public void Run() { } }",
        RiskScore = riskScore
    };

    private static string CreateOutputDirectory() => Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

    private static void DeleteOutputDirectory(string outputDirectory) {
        if (Directory.Exists(outputDirectory)) {
            Directory.Delete(outputDirectory, true);
        }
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
