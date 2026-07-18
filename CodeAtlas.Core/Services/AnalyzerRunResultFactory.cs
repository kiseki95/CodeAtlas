using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

internal static class AnalyzerRunResultFactory {
    public static AnalyzerRunResult Create(
        string solutionPath,
        AnalysisOutputDirectories directories,
        SolutionAnalysisResult analysis,
        AnalysisOutputPreparation outputPreparation,
        OutputCompressionResult compression,
        IReadOnlyList<string> exportedMetadataPaths,
        string? zipArchivePath) {
        return new AnalyzerRunResult {
            SolutionPath = solutionPath,
            OutputDirectory = directories.Root,
            MarkdownDirectory = directories.Markdown,
            ReviewPackagesDirectory = directories.ReviewPackages,
            ArchivesDirectory = directories.Archives,
            MetadataDirectory = directories.Metadata,
            DiffReviewDirectory = directories.DiffReview,
            CompressedOutputDirectory = directories.Compressed,
            ProjectCount = analysis.Projects.Count,
            OutputFileCount = compression.ArchiveFilePaths.Count +
                exportedMetadataPaths.Count,
            ZipArchivePath = zipArchivePath,
            ExportedMarkdownPaths =
                outputPreparation.ExportedMarkdownPaths,
            ExportedReviewPackagePaths =
                outputPreparation.ExportedReviewPackagePaths,
            ExportedMetadataPaths = exportedMetadataPaths,
            ExportedCompressedPaths =
                compression.GeneratedArtifactPaths,
            IsTokenCompressed = compression.IsCompressed,
            CompressionOriginalTokenCount =
                compression.OriginalTokenCount,
            CompressionCompressedTokenCount =
                compression.CompressedTokenCount,
            CompressionSavedTokenCount = compression.SavedTokenCount,
            CompressionSavingsRatio = compression.SavingsRatio
        };
    }
}
