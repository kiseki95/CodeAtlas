using CodeAtlas.Core.Models;
using TokenAwareDictionaryCompression.Results;

namespace CodeAtlas.Core.OutputCompression;

internal static class OutputCompressionResultFactory {
    public static OutputCompressionResult PassThrough(
        bool isEnabled,
        IReadOnlyList<string> sourcePaths,
        int? sourceFileCount = null) {
        return new OutputCompressionResult {
            IsEnabled = isEnabled,
            IsCompressed = false,
            ArchiveFilePaths = sourcePaths,
            SourceFileCount = sourceFileCount ?? sourcePaths.Count
        };
    }

    public static OutputCompressionResult NotCompressed(
        CompressionInput input,
        IReadOnlyList<string> sourcePaths,
        CompressionStatistics statistics) {
        return Create(
            input,
            statistics,
            isCompressed: false,
            sourcePaths,
            generatedArtifactPaths: Array.Empty<string>(),
            dictionaryEntryCount: 0);
    }

    public static OutputCompressionResult Compressed(
        CompressionInput input,
        IReadOnlyList<string> artifactPaths,
        CompressionStatistics statistics,
        int dictionaryEntryCount) {
        return Create(
            input,
            statistics,
            isCompressed: true,
            artifactPaths,
            artifactPaths,
            dictionaryEntryCount);
    }

    public static OutputCompressionResult Failure(
        IReadOnlyList<string> sourcePaths,
        Exception exception) {
        return new OutputCompressionResult {
            IsEnabled = true,
            IsCompressed = false,
            FailureReason = $"{exception.GetType().Name}: {exception.Message}",
            ArchiveFilePaths = sourcePaths,
            SourceFileCount = sourcePaths.Count
        };
    }

    private static OutputCompressionResult Create(
        CompressionInput input,
        CompressionStatistics statistics,
        bool isCompressed,
        IReadOnlyList<string> archiveFilePaths,
        IReadOnlyList<string> generatedArtifactPaths,
        int dictionaryEntryCount) {
        return new OutputCompressionResult {
            IsEnabled = true,
            IsCompressed = isCompressed,
            ArchiveFilePaths = archiveFilePaths,
            GeneratedArtifactPaths = generatedArtifactPaths,
            SourceFileCount = input.SourceFiles.Count,
            CSharpBlockCount = input.CSharpBlockCount,
            DependencyMapBlockCount = input.DependencyMapBlockCount,
            CandidateCount = input.Candidates.Count,
            DiagnosticCount = input.DiagnosticCount,
            DictionaryEntryCount = dictionaryEntryCount,
            OriginalTokenCount = statistics.OriginalTokenCount,
            CompressedTokenCount = statistics.CompressedTokenCount,
            DictionaryTokenCount = statistics.DictionaryTokenCount,
            SavedTokenCount = statistics.SavedTokenCount,
            SavingsRatio = statistics.SavingsRatio
        };
    }
}
