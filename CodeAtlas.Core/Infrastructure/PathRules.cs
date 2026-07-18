using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace CodeAtlas.Core.Infrastructure;

internal static class PathRules {
    private static readonly ConcurrentDictionary<string, Regex>
        WildcardRegexCache = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsExcludedDirectory(
        string fullPath,
        HashSet<string> excludedNames) {
        var segments = fullPath.Split(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        return segments.Any(excludedNames.Contains);
    }

    public static bool IsExcludedFilePattern(
        string fileName,
        IEnumerable<string> patterns) {
        return patterns.Any(pattern =>
            Wildcard(pattern).IsMatch(fileName));
    }

    private static Regex Wildcard(string pattern) {
        return WildcardRegexCache.GetOrAdd(
            pattern,
            static value => {
                var regex = "^" + Regex.Escape(value)
                    .Replace(@"\*", ".*")
                    .Replace(@"\?", ".") + "$";
                return new Regex(
                    regex,
                    RegexOptions.IgnoreCase |
                    RegexOptions.Compiled |
                    RegexOptions.CultureInvariant);
            });
    }
}
