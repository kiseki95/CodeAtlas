using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Tests;

public sealed class MarkdownRegionRewriterTests {
    [Fact]
    public void Rewrite_ReplacesMultipleRegionsWithoutChangingSurroundingContent() {
        const string original = "prefix AAA middle BBB suffix";
        var regions = new[] {
            CreateRegion("second", original.IndexOf("BBB", StringComparison.Ordinal), "BBB"),
            CreateRegion("first", original.IndexOf("AAA", StringComparison.Ordinal), "AAA")
        };
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal) { ["first"] = "X", ["second"] = "YY" };

        var rewritten = MarkdownRegionRewriter.Rewrite(original, regions, replacements);

        Assert.Equal("prefix X middle YY suffix", rewritten);
    }

    [Fact]
    public void Rewrite_WhenSourceChangedAfterExtraction_ThrowsInsteadOfApplyingStaleOffsets() {
        const string original = "prefix AAA suffix";
        var regions = new[] { CreateRegion("first", original.IndexOf("AAA", StringComparison.Ordinal), "AAA") };
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal) { ["first"] = "X" };

        var exception = Assert.Throws<InvalidOperationException>(() => MarkdownRegionRewriter.Rewrite("prefix AXA suffix", regions, replacements));

        Assert.Contains("変更されました", exception.Message, StringComparison.Ordinal);
    }

    private static ExtractedMarkdownRegion CreateRegion(string documentId, int start, string content) => new() {
        DocumentId = documentId,
        SourceFilePath = "source.md",
        RelativeSourcePath = "source.md",
        Kind = MarkdownRegionKind.CSharpCode,
        RegionIndex = 0,
        ContentStart = start,
        ContentLength = content.Length,
        Content = content
    };
}
