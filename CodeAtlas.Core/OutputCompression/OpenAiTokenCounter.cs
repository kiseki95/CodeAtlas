using CodeAtlas.Core.Models;
using Microsoft.ML.Tokenizers;
using TokenAwareDictionaryCompression.Tokenization;

namespace CodeAtlas.Core.OutputCompression;

internal sealed record OpenAiTokenizationProfile(OpenAiTargetModel Model, string ModelId, string EncodingName) {
    public static OpenAiTokenizationProfile Resolve(OpenAiTargetModel model) => model switch {
        OpenAiTargetModel.Gpt54 => new(model, "gpt-5.4", "o200k_base"),
        OpenAiTargetModel.Gpt55 => new(model, "gpt-5.5", "o200k_base"),
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Unsupported OpenAI target model.")
    };
}

internal sealed class OpenAiTokenCounter : ITokenCounter {
    private static readonly object O200kLock = new();
    private static readonly Lazy<TiktokenTokenizer> O200kTokenizer = new(() => TiktokenTokenizer.CreateForEncoding("o200k_base"), LazyThreadSafetyMode.ExecutionAndPublication);
    private readonly TiktokenTokenizer _tokenizer;

    public OpenAiTokenCounter(OpenAiTokenizationProfile profile) {
        ArgumentNullException.ThrowIfNull(profile);
        if (!string.Equals(profile.EncodingName, "o200k_base", StringComparison.Ordinal)) throw new NotSupportedException($"Unsupported tokenizer encoding: {profile.EncodingName}");
        Profile = profile;
        _tokenizer = O200kTokenizer.Value;
    }

    public OpenAiTokenizationProfile Profile { get; }

    public int CountTokens(string text) {
        if (string.IsNullOrEmpty(text)) return 0;
        lock (O200kLock) return _tokenizer.CountTokens(text);
    }
}
