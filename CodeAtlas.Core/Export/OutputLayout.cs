namespace CodeAtlas.Core.Export;

public static class OutputLayout {
    public const string MarkdownDirectoryName = "01_通常Markdown";
    public const string DiffReviewDirectoryName = "02_差分レビュー";
    public const string CompressedDirectoryName = "03_圧縮Markdown";
    public const string MetadataDirectoryName = "04_解析情報";
    public const string ArchivesDirectoryName = "05_ZIPアーカイブ";
    public const string SnapshotHistoryDirectoryName = "スナップショット履歴";
    public const string LatestSnapshotFileName = "CodeAtlas.snapshot.latest.json";

    private static readonly IReadOnlyDictionary<string, string> LegacyDirectoryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        ["markdown"] = MarkdownDirectoryName,
        ["diff-review"] = DiffReviewDirectoryName,
        ["compressed"] = CompressedDirectoryName,
        ["metadata"] = MetadataDirectoryName,
        ["archives"] = ArchivesDirectoryName
    };

    public static string GetMetadataDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, MetadataDirectoryName);

    public static string GetDiffReviewDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, DiffReviewDirectoryName);

    public static string GetMarkdownDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, MarkdownDirectoryName);

    public static string GetArchivesDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, ArchivesDirectoryName);

    public static string GetCompressedDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, CompressedDirectoryName);

    public static string GetLatestSnapshotPath(string outputRootDirectory) => Path.Combine(GetMetadataDirectory(outputRootDirectory), LatestSnapshotFileName);

    public static string ResolveLatestSnapshotPath(string outputRootDirectory) {
        var currentPath = GetLatestSnapshotPath(outputRootDirectory);
        if (File.Exists(currentPath)) {
            return currentPath;
        }

        var legacyPath = Path.Combine(outputRootDirectory, "metadata", LatestSnapshotFileName);
        return File.Exists(legacyPath) ? legacyPath : currentPath;
    }

    internal static void MigrateLegacyDirectories(string outputRootDirectory) {
        foreach (var pair in LegacyDirectoryNames) {
            TryMoveDirectory(Path.Combine(outputRootDirectory, pair.Key), Path.Combine(outputRootDirectory, pair.Value));
        }

        TryMoveDirectory(Path.Combine(GetMetadataDirectory(outputRootDirectory), "snapshots"), Path.Combine(GetMetadataDirectory(outputRootDirectory), SnapshotHistoryDirectoryName));
    }

    private static void TryMoveDirectory(string legacyDirectory, string currentDirectory) {
        if (!Directory.Exists(legacyDirectory) || Directory.Exists(currentDirectory)) {
            return;
        }

        try {
            Directory.Move(legacyDirectory, currentDirectory);
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
