using CodeAtlas.Core.Models;
using TokenAwareDictionaryCompression.Results;

namespace CodeAtlas.Core.OutputCompression;

internal static class OutputCompressionResultFactory {
    public static OutputCompressionResult PassThrough(bool isEnabled, IReadOnlyList<string> sourcePaths, OpenAiTokenizationProfile profile, int? sourceFileCount = null) {
        return new OutputCompressionResult {
            IsEnabled = isEnabled,
            IsCompressed = false,
            TargetModel = profile.ModelId,
            TokenizerEncoding = profile.EncodingName,
            ArchiveFilePaths = sourcePaths,
            SourceFileCount = sourceFileCount ?? sourcePaths.Count
        };
    }

    public static OutputCompressionResult NotCompressed(CompressionInput input, IReadOnlyList<string> sourcePaths, CompressionStatistics statistics, OpenAiTokenizationProfile profile) {
        return Create(input.SourceFiles.Count, input.CSharpBlockCount, input.DependencyMapBlockCount, input.Candidates.Count, input.DiagnosticCount, statistics, isCompressed: false, sourcePaths, generatedArtifactPaths: Array.Empty<string>(), dictionaryEntryCount: 0, profile);
    }

    public static OutputCompressionResult Compressed(CompressionOutputInput input, IReadOnlyList<string> artifactPaths, CompressionStatistics statistics, int dictionaryEntryCount, OpenAiTokenizationProfile profile) {
        return Create(input.SourceFiles.Count, input.CSharpBlockCount, input.DependencyMapBlockCount, input.CandidateCount, input.DiagnosticCount, statistics, isCompressed: true, artifactPaths, artifactPaths, dictionaryEntryCount, profile);
    }

    public static OutputCompressionResult Failure(IReadOnlyList<string> sourcePaths, Exception exception, OpenAiTokenizationProfile profile) {
        return new OutputCompressionResult {
            IsEnabled = true,
            IsCompressed = false,
            FailureReason = $"{exception.GetType().Name}: {exception.Message}",
            TargetModel = profile.ModelId,
            TokenizerEncoding = profile.EncodingName,
            ArchiveFilePaths = sourcePaths,
            SourceFileCount = sourcePaths.Count
        };
    }

    private static OutputCompressionResult Create(int sourceFileCount, int cSharpBlockCount, int dependencyMapBlockCount, int candidateCount, int diagnosticCount, CompressionStatistics statistics, bool isCompressed, IReadOnlyList<string> archiveFilePaths, IReadOnlyList<string> generatedArtifactPaths, int dictionaryEntryCount, OpenAiTokenizationProfile profile) {
        return new OutputCompressionResult {
            IsEnabled = true,
            IsCompressed = isCompressed,
            TargetModel = profile.ModelId,
            TokenizerEncoding = profile.EncodingName,
            ArchiveFilePaths = archiveFilePaths,
            GeneratedArtifactPaths = generatedArtifactPaths,
            SourceFileCount = sourceFileCount,
            CSharpBlockCount = cSharpBlockCount,
            DependencyMapBlockCount = dependencyMapBlockCount,
            CandidateCount = candidateCount,
            DiagnosticCount = diagnosticCount,
            DictionaryEntryCount = dictionaryEntryCount,
            OriginalTokenCount = statistics.OriginalTokenCount,
            CompressedTokenCount = statistics.CompressedTokenCount,
            DictionaryTokenCount = statistics.DictionaryTokenCount,
            SavedTokenCount = statistics.SavedTokenCount,
            SavingsRatio = statistics.SavingsRatio
        };
    }
}
