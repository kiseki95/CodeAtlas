using System.IO.Compression;
using System.Text.Json;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;
using CodeAtlas.Core.Services;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Tests.Export;

public sealed class ArtifactPipelineIntegrationTests {
    [Fact]
    public async Task FullThenDiffRun_ProducesCrossReferencedMarkdownSnapshotAndZipArtifacts() {
        var root = CreateDirectory();
        try {
            var coordinator = new AnalysisOutputCoordinator();
            var baselineResult = CreateAnalysisResult(root, modifiedSource: "var version = 1;", includeDeleted: true, includeAdded: false);
            var fullRequest = CreateRequest(root, SnapshotDiffMode.None, enableTokenCompression: false);
            var fullOptions = AnalyzerOptionsFactory.Create(fullRequest);

            var fullPreparation = await coordinator.PrepareAsync(fullRequest, baselineResult, fullOptions, root);
            var firstLatestPath = await coordinator.CommitSnapshotAsync(fullPreparation, root);

            Assert.False(fullPreparation.IsDiffOutput);
            Assert.Equal(["00_solution-overview.md", "00_solution-dependency-graph.md", "01_Application.md", "02_Domain.md"], fullPreparation.ExportedMarkdownPaths.Select(Path.GetFileName));
            Assert.All(fullPreparation.ExportedMarkdownPaths, path => Assert.True(File.Exists(path), path));
            Assert.True(File.Exists(firstLatestPath));
            Assert.StartsWith(OutputLayout.GetMetadataDirectory(root), firstLatestPath, StringComparison.OrdinalIgnoreCase);

            var currentResult = CreateAnalysisResult(root, modifiedSource: "var password = \"CURRENT_SECRET\"; var version = 2;", includeDeleted: false, includeAdded: true);
            var diffRequest = CreateRequest(root, SnapshotDiffMode.AgainstPreviousOutput, enableTokenCompression: true);
            var diffOptions = AnalyzerOptionsFactory.Create(diffRequest);

            var diffPreparation = await coordinator.PrepareAsync(diffRequest, currentResult, diffOptions, root);
            var secondLatestPath = await coordinator.CommitSnapshotAsync(diffPreparation, root);

            Assert.True(diffPreparation.IsDiffOutput);
            Assert.NotNull(diffPreparation.SnapshotDiff);
            Assert.Equal(1, diffPreparation.SnapshotDiff.Files.Count(file => file.ChangeKind == SnapshotChangeKind.Added));
            Assert.Equal(1, diffPreparation.SnapshotDiff.Files.Count(file => file.ChangeKind == SnapshotChangeKind.Modified));
            Assert.Equal(1, diffPreparation.SnapshotDiff.Files.Count(file => file.ChangeKind == SnapshotChangeKind.Deleted));
            Assert.Contains(diffPreparation.SnapshotDiff.Files, file => file.ChangeKind == SnapshotChangeKind.Unchanged);
            Assert.Equal(8, diffPreparation.ExportedMarkdownPaths.Count);

            var changedFilesPath = FindArtifact(diffPreparation.ExportedMarkdownPaths, "01_changed-files.md");
            var changedContentPath = FindArtifact(diffPreparation.ExportedMarkdownPaths, "02_changed-content.md");
            var changedFiles = await File.ReadAllTextAsync(changedFilesPath);
            var changedContent = await File.ReadAllTextAsync(changedContentPath);
            Assert.Contains("## Added", changedFiles);
            Assert.Contains("## Modified", changedFiles);
            Assert.Contains("## Deleted", changedFiles);
            Assert.Contains("- ChangeKind: Added", changedContent);
            Assert.Contains("- ChangeKind: Modified", changedContent);
            Assert.Contains("## Deleted Files", changedContent);
            Assert.Contains("<MASKED:PASSWORD>", changedContent);
            Assert.DoesNotContain("CURRENT_SECRET", changedContent);

            var latestSnapshot = await CodeAtlasSnapshotStore.TryLoadAsync(secondLatestPath);
            Assert.NotNull(latestSnapshot);
            Assert.Contains(latestSnapshot.Files, file => file.RelativePath.EndsWith("Added.cs", StringComparison.Ordinal));
            Assert.DoesNotContain(latestSnapshot.Files, file => file.RelativePath.EndsWith("Deleted.cs", StringComparison.Ordinal));

            var archiveInputs = diffPreparation.ExportedMarkdownPaths.Concat(diffPreparation.ExportedMetadataPaths).Append(secondLatestPath).ToArray();
            var zipPath = ZipArchiveExporter.Export(currentResult.SolutionPath, root, ZipOutputMode.SingleArchive, archiveInputs);
            Assert.NotNull(zipPath);
            Assert.True(File.Exists(zipPath));
            Assert.StartsWith(OutputLayout.GetArchivesDirectory(root), zipPath, StringComparison.OrdinalIgnoreCase);
            using var archive = ZipFile.OpenRead(zipPath);
            var entryNames = archive.Entries.Select(entry => entry.FullName).ToArray();
            Assert.Contains(entryNames, name => name.StartsWith(OutputLayout.GetRelativeMarkdownDirectory() + "/", StringComparison.Ordinal));
            Assert.Contains(entryNames, name => name.StartsWith(OutputLayout.GetRelativeDiffReviewDirectory() + "/", StringComparison.Ordinal));
            Assert.Contains(entryNames, name => name.StartsWith(OutputLayout.MetadataDirectoryName + "/", StringComparison.Ordinal));
            Assert.Equal(entryNames.Distinct(StringComparer.OrdinalIgnoreCase).Count(), entryNames.Length);

            using var snapshotDocument = JsonDocument.Parse(await File.ReadAllTextAsync(secondLatestPath));
            Assert.Equal("CodeAtlas", snapshotDocument.RootElement.GetProperty("ToolName").GetString());
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task DiffRun_WithoutRequiredBaselineFailsBeforePublishingArtifacts() {
        var root = CreateDirectory();
        try {
            var request = CreateRequest(root, SnapshotDiffMode.AgainstPreviousOutput, enableTokenCompression: false);
            request.RequireBaselineSnapshot = true;
            var coordinator = new AnalysisOutputCoordinator();

            var analysis = CreateAnalysisResult(root, "var version = 1;", true, false);
            await Assert.ThrowsAsync<InvalidOperationException>(() => coordinator.PrepareAsync(request, analysis, AnalyzerOptionsFactory.Create(request), root));

            Assert.False(Directory.Exists(OutputLayout.GetDiffReviewDirectory(root)));
            Assert.False(Directory.Exists(OutputLayout.GetMetadataDirectory(root)));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task DiffRun_WithoutOptionalBaselineExportsEveryFileAsAdded() {
        var root = CreateDirectory();
        try {
            var request = CreateRequest(root, SnapshotDiffMode.AgainstPreviousOutput, enableTokenCompression: false);
            request.RequireBaselineSnapshot = false;
            var coordinator = new AnalysisOutputCoordinator();

            var preparation = await coordinator.PrepareAsync(request, CreateAnalysisResult(root, "var version = 1;", false, true), AnalyzerOptionsFactory.Create(request), root);

            Assert.NotNull(preparation.SnapshotDiff);
            Assert.NotEmpty(preparation.SnapshotDiff.Files);
            Assert.All(preparation.SnapshotDiff.Files, file => Assert.Equal(SnapshotChangeKind.Added, file.ChangeKind));
            Assert.Equal(8, preparation.ExportedMarkdownPaths.Count);
            Assert.Equal(4, preparation.ExportedMarkdownPaths.Count(path => path.StartsWith(OutputLayout.GetDiffReviewDirectory(root), StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(4, preparation.ExportedMarkdownPaths.Count(path => path.StartsWith(OutputLayout.GetMarkdownDirectory(root), StringComparison.OrdinalIgnoreCase)));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task DiffRun_AfterCompressedOutputRegeneratesFullMarkdownWhenCompressionIsDisabled() {
        var root = CreateDirectory();
        try {
            var coordinator = new AnalysisOutputCoordinator();
            var fullRequest = CreateRequest(root, SnapshotDiffMode.None, enableTokenCompression: false);
            var baseline = CreateAnalysisResult(root, "var version = 1;", true, false);
            var fullPreparation = await coordinator.PrepareAsync(fullRequest, baseline, AnalyzerOptionsFactory.Create(fullRequest), root);
            await coordinator.CommitSnapshotAsync(fullPreparation, root);

            var reviewDirectory = OutputLayout.GetReviewDirectory(root);
            File.WriteAllText(Path.Combine(reviewDirectory, OutputLayout.CompressionManifestFileName), "{}");
            File.WriteAllText(Path.Combine(reviewDirectory, "00_compression-dictionary.txt"), "dictionary");

            var diffRequest = CreateRequest(root, SnapshotDiffMode.AgainstPreviousOutput, enableTokenCompression: false);
            var current = CreateAnalysisResult(root, "var version = 2;", false, true);
            var preparation = await coordinator.PrepareAsync(diffRequest, current, AnalyzerOptionsFactory.Create(diffRequest), root);
            var compression = await new OutputCompressionCoordinator().CompressAsync(preparation.ExportedMarkdownPaths, root, diffRequest);

            Assert.False(compression.IsCompressed);
            Assert.Equal(8, preparation.ExportedMarkdownPaths.Count);
            Assert.Equal(4, preparation.ExportedMarkdownPaths.Count(path => path.StartsWith(OutputLayout.GetMarkdownDirectory(root), StringComparison.OrdinalIgnoreCase)));
            Assert.False(OutputLayout.HasCompressionArtifacts(root));
            Assert.False(File.Exists(Path.Combine(reviewDirectory, "00_compression-dictionary.txt")));
        } finally {
            DeleteDirectory(root);
        }
    }

    private static AnalyzerRunRequest CreateRequest(string root, SnapshotDiffMode mode, bool enableTokenCompression) => new() {
        SolutionPath = Path.Combine(root, "Sample.sln"),
        OutputDirectory = root,
        SnapshotDiffMode = mode,
        RequireBaselineSnapshot = mode != SnapshotDiffMode.None,
        EnableTokenCompression = enableTokenCompression,
        OutputDetailMode = MarkdownDetailMode.Full,
        MaskSecrets = true,
        IncludeChangedFileContent = true,
        IncludeDeletedFileEntries = true
    };

    private static SolutionAnalysisResult CreateAnalysisResult(string root, string modifiedSource, bool includeDeleted, bool includeAdded) {
        var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = Path.Combine(root, "Sample.sln") };
        var application = CreateProject(root, "Application");
        application.ProjectReferences.Add("Domain");
        application.CodeFiles.Add(CreateCodeFile(root, "Application", "Unchanged.cs", "namespace Application; public sealed class Unchanged { }"));
        application.CodeFiles.Add(CreateCodeFile(root, "Application", "Modified.cs", $"namespace Application; public sealed class Modified {{ public void Run() {{ {modifiedSource} }} }}"));
        if (includeDeleted) {
            application.CodeFiles.Add(CreateCodeFile(root, "Application", "Deleted.cs", "namespace Application; public sealed class Deleted { }"));
        }
        if (includeAdded) {
            application.CodeFiles.Add(CreateCodeFile(root, "Application", "Added.cs", "namespace Application; public sealed class Added { }"));
        }
        application.NonCodeFiles.Add(new NonCodeFileAnalysisResult {
            FilePath = Path.Combine(root, "Application", "appsettings.json"),
            RelativeFilePath = "Application/appsettings.json",
            FileName = "appsettings.json",
            Content = "{\"setting\":true}"
        });
        application.NamespaceMap["Application"] = ["Modified.cs"];
        application.NamespaceDependencyMap["Application"] = ["Domain"];
        application.UsingCounts["System"] = 2;

        var domain = CreateProject(root, "Domain");
        domain.CodeFiles.Add(CreateCodeFile(root, "Domain", "Entity.cs", "namespace Domain; public sealed class Entity { public int Id { get; set; } }"));
        result.Projects.Add(application);
        result.Projects.Add(domain);
        return result;
    }

    private static ProjectAnalysisResult CreateProject(string root, string name) => new() {
        ProjectName = name,
        ProjectPath = Path.Combine(root, name, $"{name}.csproj"),
        RelativeProjectPath = $"{name}/{name}.csproj"
    };

    private static CodeFileAnalysisResult CreateCodeFile(string root, string projectName, string fileName, string source) => new() {
        FilePath = Path.Combine(root, projectName, fileName),
        RelativeFilePath = $"{projectName}/{fileName}",
        FileName = fileName,
        SourceCode = source
    };

    private static string FindArtifact(IEnumerable<string> paths, string fileName) => paths.Single(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase));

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
