using CodeAtlas.Core.Export;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Export;

public sealed class OutputLayoutTests {
    [Fact]
    public void DirectoryNames_AreOrderedAndUnderstandableInJapanese() {
        Assert.Equal("01_通常Markdown", OutputLayout.MarkdownDirectoryName);
        Assert.Equal("02_差分レビュー", OutputLayout.DiffReviewDirectoryName);
        Assert.Equal("03_圧縮Markdown", OutputLayout.CompressedDirectoryName);
        Assert.Equal("04_解析情報", OutputLayout.MetadataDirectoryName);
        Assert.Equal("05_ZIPアーカイブ", OutputLayout.ArchivesDirectoryName);
        Assert.Equal("スナップショット履歴", OutputLayout.SnapshotHistoryDirectoryName);
    }

    [Fact]
    public void Create_MigratesLegacyOutputDirectoriesWithoutLosingFiles() {
        var root = CreateOutputDirectory();
        try {
            var legacyDirectories = new Dictionary<string, string> {
                ["markdown"] = OutputLayout.MarkdownDirectoryName,
                ["diff-review"] = OutputLayout.DiffReviewDirectoryName,
                ["compressed"] = OutputLayout.CompressedDirectoryName,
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
