using TokenAwareDictionaryCompression.Tokenization;

namespace CodeAtlas.Core.OutputCompression;

internal sealed class ApproximateTokenCounter : ITokenCounter {
    public int CountTokens(string text) {
        if (string.IsNullOrEmpty(text)) {
            return 0;
        }

        var tokenCount = 0;
        var wordLength = 0;

        foreach (var ch in text) {
            if (char.IsLetterOrDigit(ch) || ch == '_') {
                wordLength++;
                continue;
            }

            tokenCount += EstimateWordTokens(wordLength);
            wordLength = 0;

            if (!char.IsWhiteSpace(ch)) {
                tokenCount++;
            }
        }

        tokenCount += EstimateWordTokens(wordLength);
        return tokenCount;
    }

    private static int EstimateWordTokens(int length) {
        if (length <= 0) {
            return 0;
        }

        return Math.Max(
            1,
            (int)Math.Ceiling(length / 4.0));
    }
}
