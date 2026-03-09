namespace CodeAtlas.Core.Export;

internal static class OutputLayout {
    public const string MarkdownDirectoryName = "markdown";
    public const string ReviewPackagesDirectoryName = "review-packages";
    public const string ArchivesDirectoryName = "archives";

    public static string GetMarkdownDirectory(string outputRootDirectory)
        => Path.Combine(outputRootDirectory, MarkdownDirectoryName);

    public static string GetReviewPackagesDirectory(string outputRootDirectory)
        => Path.Combine(outputRootDirectory, ReviewPackagesDirectoryName);

    public static string GetArchivesDirectory(string outputRootDirectory)
        => Path.Combine(outputRootDirectory, ArchivesDirectoryName);
}