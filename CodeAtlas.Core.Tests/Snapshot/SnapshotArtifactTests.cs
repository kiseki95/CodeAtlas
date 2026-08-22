using System.Text.Json;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Tests.Snapshot;

public sealed class SnapshotArtifactTests {
    [Fact]
    public void Build_CapturesOrderedProjectsFilesHashesAndNormalizedPaths() {
        var root = CreateDirectory();
        try {
            var sourcePath = Path.Combine(root, "Sample.cs");
            File.WriteAllText(sourcePath, "physical source");
            var result = new SolutionAnalysisResult { SolutionName = "Sample.sln", SolutionPath = Path.Combine(root, "Sample.sln") };
            result.SolutionLevelFiles.Add(CreateNonCodeFile(root, "Directory.Build.props", "<Project />"));
            var zulu = CreateProject(root, "Zulu");
            zulu.ProjectReferences.Add("Alpha");
            zulu.CodeFiles.Add(CreateCodeFile(sourcePath, "Zulu\\Sample.cs", "namespace Zulu; public class Sample { }"));
            zulu.NonCodeFiles.Add(CreateNonCodeFile(root, "Zulu\\appsettings.json", "{\"enabled\":true}"));
            result.Projects.Add(zulu);
            result.Projects.Add(CreateProject(root, "Alpha"));

            var snapshot = CodeAtlasSnapshotBuilder.Build(result, ProjectExportScope.AllProjectsInSolution, includeReferencedProjects: true);

            Assert.Equal("Sample.sln", snapshot.SolutionName);
            Assert.Equal(ProjectExportScope.AllProjectsInSolution.ToString(), snapshot.ProjectExportScope);
            Assert.True(snapshot.IncludeReferencedProjects);
            Assert.Equal(["Alpha", "Zulu"], snapshot.Projects.Select(project => project.ProjectName));
            Assert.All(snapshot.Files, file => Assert.DoesNotContain('\\', file.RelativePath));
            var codeFile = snapshot.Files.Single(file => file.IsCodeFile);
            Assert.Equal(SnapshotHashService.ComputeSha256("namespace Zulu; public class Sample { }"), codeFile.ContentHash);
            Assert.Equal("namespace Zulu; public class Sample { }".Length, codeFile.Length);
            Assert.NotEqual(DateTimeOffset.MinValue, codeFile.LastWriteTimeUtc);
            Assert.Contains(snapshot.Files, file => file.ProjectName == "(solution)" && !file.IsCodeFile);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Compare_ReportsAddedModifiedDeletedAndUnchangedFilesDeterministically() {
        var baseline = CreateSnapshot([
            CreateFile("Sample", "Sample/Unchanged.cs", "same"),
            CreateFile("Sample", "Sample/Modified.cs", "before"),
            CreateFile("Sample", "Sample/Deleted.cs", "deleted")
        ]);
        var current = CreateSnapshot([
            CreateFile("sample", "Sample\\Modified.cs", "after"),
            CreateFile("Sample", "Sample/Added.cs", "added"),
            CreateFile("Sample", "Sample/Unchanged.cs", "same")
        ]);

        var diff = CodeAtlasSnapshotComparer.Compare(baseline, current);

        Assert.Equal(4, diff.Files.Count);
        Assert.Equal(SnapshotChangeKind.Added, Find(diff, "Added.cs").ChangeKind);
        Assert.Equal(SnapshotChangeKind.Modified, Find(diff, "Modified.cs").ChangeKind);
        Assert.Equal(SnapshotChangeKind.Unchanged, Find(diff, "Unchanged.cs").ChangeKind);
        Assert.Equal(SnapshotChangeKind.Deleted, Find(diff, "Deleted.cs").ChangeKind);
        Assert.True(Find(diff, "Added.cs").ExistsInCurrentSource);
        Assert.False(Find(diff, "Deleted.cs").ExistsInCurrentSource);
        Assert.Equal(3, diff.ChangedFiles.Count());
    }

    [Fact]
    public void Compare_WithoutBaselineTreatsEveryCurrentFileAsAdded() {
        var current = CreateSnapshot([CreateFile("B", "B/Z.cs", "z"), CreateFile("A", "A/A.cs", "a")]);

        var diff = CodeAtlasSnapshotComparer.Compare(null, current);

        Assert.Equal(2, diff.Files.Count);
        Assert.All(diff.Files, file => Assert.Equal(SnapshotChangeKind.Added, file.ChangeKind));
        Assert.Equal(["A/A.cs", "B/Z.cs"], diff.Files.Select(file => file.RelativePath));
    }

    [Fact]
    public void CompatibilityValidator_AcceptsEquivalentSnapshotAndRejectsEveryIncompatibleDimension() {
        var baseline = CreateCompatibleSnapshot();

        SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot());
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(schemaVersion: 2)));
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(toolName: "OtherTool")));
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(solutionName: "Other.sln")));
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(scope: ProjectExportScope.SelectedProjects.ToString())));
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(includeReferencedProjects: true)));
        Assert.Throws<InvalidOperationException>(() => SnapshotCompatibilityValidator.Validate(baseline, CreateCompatibleSnapshot(projectName: "Other")));
    }

    [Fact]
    public async Task Store_StagesPromotesAndLoadsValidSnapshotArtifacts() {
        var root = CreateDirectory();
        try {
            var snapshot = CreateCompatibleSnapshot();

            var historyPath = await CodeAtlasSnapshotStore.StageHistoryAsync(snapshot, root);
            var latestPath = await CodeAtlasSnapshotStore.PromoteToLatestAsync(historyPath, root);
            var loaded = await CodeAtlasSnapshotStore.TryLoadLatestAsync(root);

            Assert.StartsWith(CodeAtlasSnapshotStore.GetSnapshotsDirectory(root), historyPath, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(OutputLayout.GetLatestSnapshotPath(root), latestPath);
            Assert.True(File.Exists(historyPath));
            Assert.True(File.Exists(latestPath));
            Assert.Equal(snapshot.SolutionName, loaded?.SolutionName);
            Assert.Equal(snapshot.Projects.Single().ProjectName, loaded?.Projects.Single().ProjectName);
            Assert.False((await File.ReadAllBytesAsync(latestPath)).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(latestPath));
            Assert.Equal(1, document.RootElement.GetProperty("SchemaVersion").GetInt32());
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task Store_MissingInvalidAndInvalidPromotionInputsFailSafely() {
        var root = CreateDirectory();
        try {
            Assert.Null(await CodeAtlasSnapshotStore.TryLoadAsync(null));
            Assert.Null(await CodeAtlasSnapshotStore.TryLoadAsync(Path.Combine(root, "missing.json")));
            var invalidPath = Path.Combine(root, "invalid.json");
            await File.WriteAllTextAsync(invalidPath, "{ invalid json");

            await Assert.ThrowsAsync<InvalidOperationException>(() => CodeAtlasSnapshotStore.TryLoadAsync(invalidPath));
            await Assert.ThrowsAsync<FileNotFoundException>(() => CodeAtlasSnapshotStore.PromoteToLatestAsync(Path.Combine(root, "missing.json"), root));
        } finally {
            DeleteDirectory(root);
        }
    }

    private static SnapshotDiffFile Find(SnapshotDiffResult diff, string fileName) => diff.Files.Single(file => file.RelativePath.EndsWith(fileName, StringComparison.Ordinal));

    private static CodeAtlasSnapshot CreateSnapshot(IEnumerable<FileSnapshot> files) => new() { Files = files.ToList() };

    private static FileSnapshot CreateFile(string projectName, string relativePath, string content) => new() {
        ProjectName = projectName,
        RelativePath = relativePath,
        ContentHash = SnapshotHashService.ComputeSha256(content)
    };

    private static CodeAtlasSnapshot CreateCompatibleSnapshot(int schemaVersion = 1, string toolName = "CodeAtlas", string solutionName = "Sample.sln", string? scope = null, bool includeReferencedProjects = false, string projectName = "Sample") => new() {
        SchemaVersion = schemaVersion,
        ToolName = toolName,
        SolutionName = solutionName,
        ProjectExportScope = scope ?? ProjectExportScope.LoadedProjectsOnly.ToString(),
        IncludeReferencedProjects = includeReferencedProjects,
        Projects = [new ProjectSnapshot { ProjectName = projectName, RelativeProjectPath = $"{projectName}/{projectName}.csproj" }]
    };

    private static ProjectAnalysisResult CreateProject(string root, string projectName) => new() {
        ProjectName = projectName,
        ProjectPath = Path.Combine(root, projectName, $"{projectName}.csproj"),
        RelativeProjectPath = $"{projectName}\\{projectName}.csproj"
    };

    private static CodeFileAnalysisResult CreateCodeFile(string filePath, string relativePath, string source) => new() {
        FilePath = filePath,
        RelativeFilePath = relativePath,
        FileName = Path.GetFileName(filePath),
        SourceCode = source
    };

    private static NonCodeFileAnalysisResult CreateNonCodeFile(string root, string relativePath, string content) => new() {
        FilePath = Path.Combine(root, relativePath),
        RelativeFilePath = relativePath,
        FileName = Path.GetFileName(relativePath),
        Content = content
    };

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
