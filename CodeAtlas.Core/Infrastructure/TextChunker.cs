namespace CodeAtlas.Core.Infrastructure;

internal static class TextChunker {
    public static List<string> Split(string text, int maxChars, CancellationToken cancellationToken = default) {
        if (maxChars <= 0 || text.Length <= maxChars) {
            return [text];
        }

        var result = new List<string>();
        var offset = 0;

        while (offset < text.Length) {
            cancellationToken.ThrowIfCancellationRequested();
            var take = Math.Min(maxChars, text.Length - offset);

            if (offset + take < text.Length) {
                var cut = text.AsSpan(offset, take).LastIndexOf('\n');
                if (cut > take * 0.6) {
                    result.Add(text.Substring(offset, cut + 1));
                    offset += cut + 1;
                    continue;
                }
            }

            result.Add(text.Substring(offset, take));
            offset += take;
        }

        return result;
    }
}
