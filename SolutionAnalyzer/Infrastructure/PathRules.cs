using System.Text.RegularExpressions;

namespace SolutionAnalyzer.Infrastructure;

internal static class PathRules {
    public static bool IsExcludedDirectory(string fullPath, HashSet<string> excludedNames) {
        var segments = fullPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(excludedNames.Contains);
    }

    public static bool IsExcludedFilePattern(string fileName, IEnumerable<string> patterns) {
        return patterns.Any(pattern => Wildcard(pattern).IsMatch(fileName));
    }

    private static Regex Wildcard(string pattern) {
        var regex = "^" + Regex.Escape(pattern).Replace(@"\*", ".*").Replace(@"\?", ".") + "$";
        return new Regex(regex, RegexOptions.IgnoreCase | RegexOptions.Compiled);
    }
}