using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

internal static class CompressionResultLogger {
    public static void Log(IAnalysisLogger? logger, OutputCompressionResult result, string compressedOutputDirectory) {
        if (!string.IsNullOrWhiteSpace(result.FailureReason)) {
            logger?.Warn("トークン圧縮に失敗したため、通常出力を使用します。");
            logger?.Warn(result.FailureReason);

            if (result.OriginalTokenCount > 0) {
                LogAnalysis(logger, result);
            }

            return;
        }

        if (!result.IsEnabled) {
            return;
        }

        if (!result.IsCompressed) {
            logger?.Info("トークン圧縮条件を満たさなかったため、通常出力を使用します。");
            LogAnalysis(logger, result);
            return;
        }

        logger?.Info("Token compression completed.");
        LogAnalysis(logger, result);
        logger?.Info($"Compressed output: {compressedOutputDirectory}");
    }

    private static void LogAnalysis(IAnalysisLogger? logger, OutputCompressionResult result) {
        logger?.Info($"Tokenizer: model={result.TargetModel}, encoding={result.TokenizerEncoding}, count=exact BPE");
        logger?.Info(
            "Compression analysis: " +
            $"files={result.SourceFileCount}, " +
            $"csharpBlocks={result.CSharpBlockCount}, " +
            $"dependencyMaps={result.DependencyMapBlockCount}, " +
            $"candidates={result.CandidateCount}, " +
            $"diagnostics={result.DiagnosticCount}, " +
            $"dictionary={result.DictionaryEntryCount}");
        logger?.Info(
            "Compression tokens: " +
            $"original={result.OriginalTokenCount}, " +
            $"compressed={result.CompressedTokenCount}, " +
            $"dictionary={result.DictionaryTokenCount}, " +
            $"saved={result.SavedTokenCount}, " +
            $"ratio={result.SavingsRatio:P2}");
    }
}
