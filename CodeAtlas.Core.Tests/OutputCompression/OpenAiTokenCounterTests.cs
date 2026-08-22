using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Tests.OutputCompression;

public sealed class OpenAiTokenCounterTests {
    private const string Sample = "Text tokenization is the process of splitting a string into a list of tokens.";

    [Theory]
    [InlineData(OpenAiTargetModel.Gpt54, "gpt-5.4")]
    [InlineData(OpenAiTargetModel.Gpt55, "gpt-5.5")]
    public void CountTokens_UsesExactO200kEncoding(OpenAiTargetModel model, string modelId) {
        var profile = OpenAiTokenizationProfile.Resolve(model);
        var counter = new OpenAiTokenCounter(profile);

        Assert.Equal(modelId, profile.ModelId);
        Assert.Equal("o200k_base", profile.EncodingName);
        Assert.Equal(16, counter.CountTokens(Sample));
        Assert.Equal(0, counter.CountTokens(""));
    }

    [Fact]
    public void Resolve_RejectsUnsupportedModel() => Assert.Throws<ArgumentOutOfRangeException>(() => OpenAiTokenizationProfile.Resolve((OpenAiTargetModel)999));
}
