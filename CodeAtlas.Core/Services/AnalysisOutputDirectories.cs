using CodeAtlas.Core.Export;

namespace CodeAtlas.Core.Services;

internal sealed record AnalysisOutputDirectories(string Root, string Markdown, string Archives, string Metadata, string DiffReview, string Compressed) {
    public static AnalysisOutputDirectories Create(string outputDirectory) {
        var root = Path.GetFullPath(outputDirectory);
        GeneratedFileCleaner.DeleteDirectory(Path.Combine(root, "review-packages"));
        OutputLayout.MigrateLegacyDirectories(root);
        var directories = new AnalysisOutputDirectories(
            root,
            OutputLayout.GetMarkdownDirectory(root),
            OutputLayout.GetArchivesDirectory(root),
            OutputLayout.GetMetadataDirectory(root),
            OutputLayout.GetDiffReviewDirectory(root),
            OutputLayout.GetCompressedDirectory(root));

        foreach (var directory in directories.RequiredDirectories) {
            Directory.CreateDirectory(directory);
        }

        return directories;
    }

    private IEnumerable<string> RequiredDirectories => [
        Root,
        Markdown,
        Archives,
        Metadata
    ];
}
