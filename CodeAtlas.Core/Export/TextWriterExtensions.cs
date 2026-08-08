namespace CodeAtlas.Core.Export;

internal static class TextWriterExtensions {
    public static TextWriter AppendLine(this TextWriter writer) {
        writer.WriteLine();
        return writer;
    }

    public static TextWriter AppendLine(this TextWriter writer, string? value) {
        writer.WriteLine(value);
        return writer;
    }
}
