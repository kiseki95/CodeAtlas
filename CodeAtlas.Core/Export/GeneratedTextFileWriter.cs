using System.Text;

namespace CodeAtlas.Core.Export;

internal static class GeneratedTextFileWriter {
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    public static string Write(string directory, string fileName, StringBuilder content) {
        return Write(Path.Combine(directory, fileName), content.ToString());
    }

    public static string Write(string path, string content) {
        File.WriteAllText(path, content, Utf8WithoutBom);
        return path;
    }
}