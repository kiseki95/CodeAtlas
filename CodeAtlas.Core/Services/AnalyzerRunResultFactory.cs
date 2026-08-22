using CodeAtlas.Core.Models;
using CodeAtlas.Core.Analysis.Caching;

namespace CodeAtlas.Core.Services;

internal static class AnalyzerRunResultFactory {
    public static AnalyzerRunResult Create(string solutionPath, AnalysisOutputDirectories directories, int projectCount, AnalysisOutputPreparation outputPreparation, OutputCompressionResult compression, IReadOnlyList<string> exportedMetadataPaths, string? zipArchivePath, AnalysisCacheStatistics cacheStatistics) {
        return new AnalyzerRunResult {
            SolutionPath = solutionPath,
            OutputDirectory = directories.Root,
            MarkdownDirectory = compression.IsCompressed ? directories.Compressed : directories.Markdown,
            ArchivesDirectory = directories.Archives,
            MetadataDirectory = directories.Metadata,
            DiffReviewDirectory = directories.DiffReview,
            CompressedOutputDirectory = directories.Compressed,
            ProjectCount = projectCount,
            OutputFileCount = compression.ArchiveFilePaths.Count +
                exportedMetadataPaths.Count,
            CachedFileCount = cacheStatistics.HitCount,
            AnalyzedFileCount = cacheStatistics.MissCount,
            AnalysisCacheWriteCount = cacheStatistics.WriteCount,
            AnalysisCacheErrorCount = cacheStatistics.ErrorCount,
            ZipArchivePath = zipArchivePath,
            ExportedMarkdownPaths = compression.IsCompressed ? Array.Empty<string>() : outputPreparation.ExportedMarkdownPaths,
            ExportedMetadataPaths = exportedMetadataPaths,
            ExportedCompressedPaths =
                compression.GeneratedArtifactPaths,
            IsTokenCompressed = compression.IsCompressed,
            TargetModel = compression.TargetModel,
            TokenizerEncoding = compression.TokenizerEncoding,
            CompressionOriginalTokenCount =
                compression.OriginalTokenCount,
            CompressionCompressedTokenCount =
                compression.CompressedTokenCount,
            CompressionSavedTokenCount = compression.SavedTokenCount,
            CompressionSavingsRatio = compression.SavingsRatio
        };
    }
}
