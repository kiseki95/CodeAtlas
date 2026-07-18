using System.Text.RegularExpressions;

namespace CodeAtlas.Core.OutputCompression;

internal static class MarkdownCompressibleRegionExtractor {
    private static readonly Regex CSharpFenceRegex = new(
        @"(?ms)^[ \t]*```(?:csharp|cs)[ \t]*\r?\n(?<content>.*?)(?=^[ \t]*```[ \t]*(?:\r?\n|\z))",
        RegexOptions.Compiled |
        RegexOptions.CultureInvariant |
        RegexOptions.IgnoreCase |
        RegexOptions.Multiline |
        RegexOptions.Singleline);

    private static readonly Regex DependencyMapRegex = new(
        @"(?ms)^##[ \t]+(?<heading>Namespace 依存マップ|クラス依存マップ)[ \t]*\r?\n(?<content>.*?)(?=^##[ \t]+|\z)",
        RegexOptions.Compiled |
        RegexOptions.CultureInvariant |
        RegexOptions.Multiline |
        RegexOptions.Singleline);

    public static IReadOnlyList<ExtractedMarkdownRegion> Extract(
        string sourceFilePath,
        string relativeSourcePath,
        string markdown) {
        var regions = new List<ExtractedMarkdownRegion>();
        var normalizedPath = Normalize(relativeSourcePath);

        AddMatches(
            regions,
            CSharpFenceRegex.Matches(markdown),
            sourceFilePath,
            normalizedPath,
            MarkdownRegionKind.CSharpCode,
            "csharp-block");

        var mapIndex = 0;
        foreach (Match match in DependencyMapRegex.Matches(markdown)) {
            var contentGroup = match.Groups["content"];
            var heading = match.Groups["heading"].Value;
            var kind = heading.StartsWith(
                "Namespace",
                StringComparison.Ordinal)
                ? MarkdownRegionKind.NamespaceDependencyMap
                : MarkdownRegionKind.ClassDependencyMap;

            regions.Add(new ExtractedMarkdownRegion {
                DocumentId =
                    $"{normalizedPath}#dependency-map-{mapIndex:D4}",
                SourceFilePath = sourceFilePath,
                RelativeSourcePath = normalizedPath,
                Kind = kind,
                RegionIndex = mapIndex,
                ContentStart = contentGroup.Index,
                ContentLength = contentGroup.Length,
                Content = contentGroup.Value
            });

            mapIndex++;
        }

        return regions
            .OrderBy(region => region.ContentStart)
            .ToArray();
    }

    private static void AddMatches(
        ICollection<ExtractedMarkdownRegion> regions,
        MatchCollection matches,
        string sourceFilePath,
        string normalizedPath,
        MarkdownRegionKind kind,
        string documentIdSuffix) {
        var index = 0;
        foreach (Match match in matches) {
            var contentGroup = match.Groups["content"];

            regions.Add(new ExtractedMarkdownRegion {
                DocumentId =
                    $"{normalizedPath}#{documentIdSuffix}-{index:D4}",
                SourceFilePath = sourceFilePath,
                RelativeSourcePath = normalizedPath,
                Kind = kind,
                RegionIndex = index,
                ContentStart = contentGroup.Index,
                ContentLength = contentGroup.Length,
                Content = contentGroup.Value
            });

            index++;
        }
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
