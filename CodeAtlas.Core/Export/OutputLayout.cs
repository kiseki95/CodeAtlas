namespace CodeAtlas.Core.Export;

public static class OutputLayout {
    public const string ReviewDirectoryName = "AIレビュー用";
    public const string MarkdownDirectoryName = "全体解析";
    public const string DiffReviewDirectoryName = "変更差分";
    public const string MetadataDirectoryName = "解析管理データ";
    public const string ArchivesDirectoryName = "ZIPアーカイブ";
    public const string SnapshotHistoryDirectoryName = "スナップショット履歴";
    public const string LatestSnapshotFileName = "CodeAtlas.snapshot.latest.json";
    public const string CompressionManifestFileName = "compression-manifest.json";

    public static string GetMetadataDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, MetadataDirectoryName);

    public static string GetReviewDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, ReviewDirectoryName);

    public static string GetDiffReviewDirectory(string outputRootDirectory) => Path.Combine(GetReviewDirectory(outputRootDirectory), DiffReviewDirectoryName);

    public static string GetMarkdownDirectory(string outputRootDirectory) => Path.Combine(GetReviewDirectory(outputRootDirectory), MarkdownDirectoryName);

    public static string GetArchivesDirectory(string outputRootDirectory) => Path.Combine(outputRootDirectory, ArchivesDirectoryName);

    public static string GetCompressedDirectory(string outputRootDirectory) => GetReviewDirectory(outputRootDirectory);

    public static string GetRelativeMarkdownDirectory() => Path.Combine(ReviewDirectoryName, MarkdownDirectoryName).Replace('\\', '/');

    public static string GetRelativeDiffReviewDirectory() => Path.Combine(ReviewDirectoryName, DiffReviewDirectoryName).Replace('\\', '/');

    public static bool HasCompressionArtifacts(string outputRootDirectory) => File.Exists(Path.Combine(GetReviewDirectory(outputRootDirectory), CompressionManifestFileName));

    public static string GetLatestSnapshotPath(string outputRootDirectory) => Path.Combine(GetMetadataDirectory(outputRootDirectory), LatestSnapshotFileName);

    public static string ResolveLatestSnapshotPath(string outputRootDirectory) {
        var currentPath = GetLatestSnapshotPath(outputRootDirectory);
        if (File.Exists(currentPath)) {
            return currentPath;
        }

        var legacyPaths = new[] {
            Path.Combine(outputRootDirectory, "04_解析情報", LatestSnapshotFileName),
            Path.Combine(outputRootDirectory, "metadata", LatestSnapshotFileName)
        };
        return legacyPaths.FirstOrDefault(File.Exists) ?? currentPath;
    }

    internal static void MigrateLegacyDirectories(string outputRootDirectory) {
        var reviewDirectory = GetReviewDirectory(outputRootDirectory);
        TryMoveDirectory(Path.Combine(outputRootDirectory, "03_圧縮Markdown"), reviewDirectory);
        TryMoveDirectory(Path.Combine(outputRootDirectory, "compressed"), reviewDirectory);
        MigrateReviewSubdirectories(reviewDirectory);

        TryMoveDirectory(Path.Combine(outputRootDirectory, "01_通常Markdown"), GetMarkdownDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "markdown"), GetMarkdownDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "02_差分レビュー"), GetDiffReviewDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "diff-review"), GetDiffReviewDirectory(outputRootDirectory));
        MigrateReviewSubdirectories(reviewDirectory);

        TryMoveDirectory(Path.Combine(outputRootDirectory, "04_解析情報"), GetMetadataDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "metadata"), GetMetadataDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "05_ZIPアーカイブ"), GetArchivesDirectory(outputRootDirectory));
        TryMoveDirectory(Path.Combine(outputRootDirectory, "archives"), GetArchivesDirectory(outputRootDirectory));

        TryMoveDirectory(Path.Combine(GetMetadataDirectory(outputRootDirectory), "snapshots"), Path.Combine(GetMetadataDirectory(outputRootDirectory), SnapshotHistoryDirectoryName));
    }

    private static void MigrateReviewSubdirectories(string reviewDirectory) {
        TryMoveDirectory(Path.Combine(reviewDirectory, "01_通常Markdown"), Path.Combine(reviewDirectory, MarkdownDirectoryName));
        TryMoveDirectory(Path.Combine(reviewDirectory, "markdown"), Path.Combine(reviewDirectory, MarkdownDirectoryName));
        TryMoveDirectory(Path.Combine(reviewDirectory, "02_差分レビュー"), Path.Combine(reviewDirectory, DiffReviewDirectoryName));
        TryMoveDirectory(Path.Combine(reviewDirectory, "diff-review"), Path.Combine(reviewDirectory, DiffReviewDirectoryName));
    }

    private static void TryMoveDirectory(string legacyDirectory, string currentDirectory) {
        if (!Directory.Exists(legacyDirectory) || Directory.Exists(currentDirectory)) {
            return;
        }

        try {
            var parentDirectory = Path.GetDirectoryName(currentDirectory);
            if (!string.IsNullOrWhiteSpace(parentDirectory)) Directory.CreateDirectory(parentDirectory);
            Directory.Move(legacyDirectory, currentDirectory);
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
