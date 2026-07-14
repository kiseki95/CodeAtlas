using System.Text;

namespace CodeAtlas.Core.OutputCompression;

internal static class MarkdownCSharpBlockRewriter {
    public static string Rewrite(
        string originalMarkdown,
        IReadOnlyList<ExtractedCSharpBlock> blocks,
        IReadOnlyDictionary<string, string> compressedContentsByDocumentId) {
        if (blocks.Count == 0) {
            return originalMarkdown;
        }

        var builder = new StringBuilder(originalMarkdown);

        foreach (var block in blocks
                     .OrderByDescending(x => x.ContentStart)) {
            if (!compressedContentsByDocumentId.TryGetValue(
                    block.DocumentId,
                    out var compressedContent)) {
                throw new InvalidOperationException(
                    $"圧縮結果に文書が存在しません: {block.DocumentId}");
            }

            builder.Remove(
                block.ContentStart,
                block.ContentLength);

            builder.Insert(
                block.ContentStart,
                compressedContent);
        }

        return builder.ToString();
    }
}
