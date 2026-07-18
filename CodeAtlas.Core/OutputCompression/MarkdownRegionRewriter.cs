using System.Text;

namespace CodeAtlas.Core.OutputCompression;

internal static class MarkdownRegionRewriter {
    public static string Rewrite(
        string originalMarkdown,
        IReadOnlyList<ExtractedMarkdownRegion> regions,
        IReadOnlyDictionary<string, string> compressedContentsByDocumentId) {
        if (regions.Count == 0) {
            return originalMarkdown;
        }

        var builder = new StringBuilder(originalMarkdown);

        foreach (var region in regions
                     .OrderByDescending(item => item.ContentStart)) {
            if (!compressedContentsByDocumentId.TryGetValue(
                    region.DocumentId,
                    out var compressedContent)) {
                throw new InvalidOperationException(
                    $"圧縮結果に文書が存在しません: {region.DocumentId}");
            }

            builder.Remove(
                region.ContentStart,
                region.ContentLength);
            builder.Insert(
                region.ContentStart,
                compressedContent);
        }

        return builder.ToString();
    }
}
