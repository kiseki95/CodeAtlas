using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Evaluators;

internal static class ChunkRiskEvaluator {
    public static int Evaluate(CodeFileChunk chunk, CodeFileAnalysisResult file) {
        var score = file.RiskScore;

        if (chunk.Kind.Contains("Method", StringComparison.OrdinalIgnoreCase)) {
            score += 4;
        }

        if (chunk.Kind.Contains("Constructor", StringComparison.OrdinalIgnoreCase)) {
            score += 2;
        }

        if (chunk.Kind.Contains("Class:Part", StringComparison.OrdinalIgnoreCase)) {
            score += 3;
        }

        if (chunk.Content.Contains("if ", StringComparison.Ordinal) ||
            chunk.Content.Contains("switch ", StringComparison.Ordinal)) {
            score += 2;
        }

        if (chunk.Content.Contains("throw ", StringComparison.Ordinal) ||
            chunk.Content.Contains("catch ", StringComparison.Ordinal)) {
            score += 2;
        }

        return score;
    }
}