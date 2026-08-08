namespace CodeAtlas.Core.OutputCompression;

internal static class MarkdownRegionRewriter {
    public static string Rewrite(string originalMarkdown, IReadOnlyList<ExtractedMarkdownRegion> regions, IReadOnlyDictionary<string, string> compressedContentsByDocumentId) {
        using var writer = new StringWriter();
        Write(writer, originalMarkdown, regions.Select(CompressionOutputRegion.Create).ToArray(), compressedContentsByDocumentId);
        return writer.ToString();
    }

    public static void Write(TextWriter writer, string originalMarkdown, IReadOnlyList<CompressionOutputRegion> regions, IReadOnlyDictionary<string, string> compressedContentsByDocumentId, CancellationToken cancellationToken = default) {
        var sourcePosition = 0;
        foreach (var region in regions.OrderBy(item => item.ContentStart)) {
            cancellationToken.ThrowIfCancellationRequested();
            if (!compressedContentsByDocumentId.TryGetValue(region.DocumentId, out var compressedContent)) {
                throw new InvalidOperationException($"圧縮結果に文書が存在しません: {region.DocumentId}");
            }

            var contentEnd = region.ContentStart + region.ContentLength;
            if (region.ContentStart < sourcePosition || region.ContentLength < 0 || contentEnd > originalMarkdown.Length) {
                throw new InvalidOperationException($"圧縮対象領域が不正です: {region.DocumentId}");
            }

            if (CompressionOutputRegion.ComputeContentHash(originalMarkdown.AsSpan(region.ContentStart, region.ContentLength)) != region.ContentHash) {
                throw new InvalidOperationException($"圧縮対象のMarkdownが解析後に変更されました: {region.RelativeSourcePath}");
            }

            writer.Write(originalMarkdown.AsSpan(sourcePosition, region.ContentStart - sourcePosition));
            writer.Write(compressedContent);
            sourcePosition = contentEnd;
        }

        writer.Write(originalMarkdown.AsSpan(sourcePosition));
    }
}
