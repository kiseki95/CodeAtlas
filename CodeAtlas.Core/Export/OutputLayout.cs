namespace CodeAtlas.Core.Export;

internal static class OutputLayout {
    public const string MarkdownDirectoryName = "markdown";
    public const string ReviewPackagesDirectoryName = "review-packages";
    public const string ArchivesDirectoryName = "archives";
    public const string MetadataDirectoryName = "metadata";
    public const string DiffReviewDirectoryName = "diff-review";
    public const string CompressedDirectoryName = "compressed";

    public static string GetMetadataDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            MetadataDirectoryName);

    public static string GetDiffReviewDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            DiffReviewDirectoryName);

    public static string GetMarkdownDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            MarkdownDirectoryName);

    public static string GetReviewPackagesDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            ReviewPackagesDirectoryName);

    public static string GetArchivesDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            ArchivesDirectoryName);

    public static string GetCompressedDirectory(
        string outputRootDirectory)
        => Path.Combine(
            outputRootDirectory,
            CompressedDirectoryName);
}
