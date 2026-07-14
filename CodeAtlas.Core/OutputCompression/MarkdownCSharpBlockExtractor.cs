using System.Text.RegularExpressions;

namespace CodeAtlas.Core.OutputCompression;

internal static class MarkdownCSharpBlockExtractor {
    private static readonly Regex CSharpFenceRegex = new(
        @"(?ms)^[ \t]*```(?:csharp|cs)[ \t]*\r?\n(?<content>.*?)(?=^[ \t]*```[ \t]*(?:\r?\n|\z))",
        RegexOptions.Compiled |
        RegexOptions.CultureInvariant |
        RegexOptions.IgnoreCase |
        RegexOptions.Multiline |
        RegexOptions.Singleline);

    public static IReadOnlyList<ExtractedCSharpBlock> Extract(
        string sourceFilePath,
        string relativeSourcePath,
        string markdown) {
        var blocks = new List<ExtractedCSharpBlock>();
        var index = 0;

        foreach (Match match in CSharpFenceRegex.Matches(markdown)) {
            var contentGroup = match.Groups["content"];

            blocks.Add(new ExtractedCSharpBlock {
                DocumentId =
                    $"{Normalize(relativeSourcePath)}#csharp-block-{index:D4}",
                SourceFilePath = sourceFilePath,
                RelativeSourcePath = Normalize(relativeSourcePath),
                BlockIndex = index,
                ContentStart = contentGroup.Index,
                ContentLength = contentGroup.Length,
                Content = contentGroup.Value
            });

            index++;
        }

        return blocks;
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
