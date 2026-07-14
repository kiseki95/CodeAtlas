using CodeAtlas.Core.Export;

namespace CodeAtlas.Core.Services;

internal sealed record AnalysisOutputDirectories(
    string Root,
    string Markdown,
    string ReviewPackages,
    string Archives,
    string Metadata,
    string DiffReview,
    string Compressed) {
    public static AnalysisOutputDirectories Create(string outputDirectory) {
        var root = Path.GetFullPath(outputDirectory);
        var directories = new AnalysisOutputDirectories(
            root,
            OutputLayout.GetMarkdownDirectory(root),
            OutputLayout.GetReviewPackagesDirectory(root),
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
        ReviewPackages,
        Archives,
        Metadata
    ];
}
