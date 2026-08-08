using System.Text;

namespace CodeAtlas.Core.Export;

internal static class MarkdownFormatting {
    public static string NormalizePath(string path)
        => path.Replace('\\', '/');

    public static string GetFenceLanguage(string filePath) {
        return Path.GetExtension(filePath).ToLowerInvariant() switch {
            ".cs" => "csharp",
            ".csproj" or ".props" or ".targets" or ".config" or ".slnx" => "xml",
            ".json" => "json",
            ".md" => "markdown",
            ".sln" => "text",
            _ => "text"
        };
    }

    public static void AppendFencedContent(StringBuilder builder, string filePath, string content) {
        builder.AppendLine($"```{GetFenceLanguage(filePath)}");
        builder.AppendLine(content.TrimEnd());
        builder.AppendLine("```");
    }
}
