using CodeAtlas.Core.Export;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Export;

public sealed class OutputLayoutTests {
    [Fact]
    public void DirectoryNames_ArePurposeBasedAndDoNotDependOnGenerationOrder() {
        Assert.Equal("AIレビュー用", OutputLayout.ReviewDirectoryName);
        Assert.Equal("全体解析", OutputLayout.MarkdownDirectoryName);
        Assert.Equal("変更差分", OutputLayout.DiffReviewDirectoryName);
        Assert.Equal("解析管理データ", OutputLayout.MetadataDirectoryName);
        Assert.Equal("ZIPアーカイブ", OutputLayout.ArchivesDirectoryName);
        Assert.Equal("スナップショット履歴", OutputLayout.SnapshotHistoryDirectoryName);
    }

    [Fact]
    public void Create_MigratesLegacyOutputDirectoriesWithoutLosingFiles() {
        var root = CreateOutputDirectory();
        try {
            var legacyDirectories = new Dictionary<string, string> {
                ["markdown"] = Path.Combine(OutputLayout.ReviewDirectoryName, OutputLayout.MarkdownDirectoryName),
                ["diff-review"] = Path.Combine(OutputLayout.ReviewDirectoryName, OutputLayout.DiffReviewDirectoryName),
                ["compressed"] = OutputLayout.ReviewDirectoryName,
                ["metadata"] = OutputLayout.MetadataDirectoryName,
                ["archives"] = OutputLayout.ArchivesDirectoryName
            };

            foreach (var legacyName in legacyDirectories.Keys) {
                var legacyDirectory = Path.Combine(root, legacyName);
                Directory.CreateDirectory(legacyDirectory);
                File.WriteAllText(Path.Combine(legacyDirectory, $"{legacyName}.txt"), legacyName);
            }

            var legacyHistoryDirectory = Path.Combine(root, "metadata", "snapshots");
            Directory.CreateDirectory(legacyHistoryDirectory);
            File.WriteAllText(Path.Combine(legacyHistoryDirectory, "history.json"), "{}");

            AnalysisOutputDirectories.Create(root);

            foreach (var pair in legacyDirectories) {
                Assert.False(Directory.Exists(Path.Combine(root, pair.Key)));
                Assert.Equal(pair.Key, File.ReadAllText(Path.Combine(root, pair.Value, $"{pair.Key}.txt")));
            }

            Assert.True(File.Exists(Path.Combine(root, OutputLayout.MetadataDirectoryName, OutputLayout.SnapshotHistoryDirectoryName, "history.json")));
        } finally {
            DeleteOutputDirectory(root);
        }
    }

    [Fact]
    public void Create_OnlyCreatesAlwaysRequiredManagementDirectory() {
        var root = CreateOutputDirectory();
        try {
            AnalysisOutputDirectories.Create(root);

            Assert.True(Directory.Exists(root));
            Assert.True(Directory.Exists(OutputLayout.GetMetadataDirectory(root)));
            Assert.False(Directory.Exists(OutputLayout.GetReviewDirectory(root)));
            Assert.False(Directory.Exists(OutputLayout.GetArchivesDirectory(root)));
        } finally {
            DeleteOutputDirectory(root);
        }
    }

    [Fact]
    public void Create_MigratesNumberedCompressedHierarchyToPurposeBasedHierarchy() {
        var root = CreateOutputDirectory();
        try {
            var legacyCompressedDirectory = Path.Combine(root, "03_圧縮Markdown");
            var legacyMarkdownDirectory = Path.Combine(legacyCompressedDirectory, "01_通常Markdown");
            var legacyDiffDirectory = Path.Combine(legacyCompressedDirectory, "02_差分レビュー");
            Directory.CreateDirectory(legacyMarkdownDirectory);
            Directory.CreateDirectory(legacyDiffDirectory);
            File.WriteAllText(Path.Combine(legacyMarkdownDirectory, "solution.md"), "solution");
            File.WriteAllText(Path.Combine(legacyDiffDirectory, "changes.md"), "changes");
            File.WriteAllText(Path.Combine(legacyCompressedDirectory, OutputLayout.CompressionManifestFileName), "{}");

            AnalysisOutputDirectories.Create(root);

            Assert.False(Directory.Exists(legacyCompressedDirectory));
            Assert.Equal("solution", File.ReadAllText(Path.Combine(OutputLayout.GetMarkdownDirectory(root), "solution.md")));
            Assert.Equal("changes", File.ReadAllText(Path.Combine(OutputLayout.GetDiffReviewDirectory(root), "changes.md")));
            Assert.True(OutputLayout.HasCompressionArtifacts(root));
        } finally {
            DeleteOutputDirectory(root);
        }
    }

    [Fact]
    public void ResolveLatestSnapshotPath_FallsBackToLegacyMetadata() {
        var root = CreateOutputDirectory();
        try {
            var legacyPath = Path.Combine(root, "metadata", OutputLayout.LatestSnapshotFileName);
            Directory.CreateDirectory(Path.GetDirectoryName(legacyPath)!);
            File.WriteAllText(legacyPath, "{}");

            Assert.Equal(legacyPath, OutputLayout.ResolveLatestSnapshotPath(root));
        } finally {
            DeleteOutputDirectory(root);
        }
    }

    private static string CreateOutputDirectory() => Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

    private static void DeleteOutputDirectory(string outputDirectory) {
        if (Directory.Exists(outputDirectory)) {
            Directory.Delete(outputDirectory, true);
        }
    }
}
