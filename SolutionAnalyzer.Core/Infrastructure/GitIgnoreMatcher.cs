using System.Text.RegularExpressions;

namespace SolutionAnalyzer.Infrastructure;

internal sealed class GitIgnoreMatcher {
    private readonly string _rootDir;
    private readonly List<GitIgnoreRule> _rules;

    private GitIgnoreMatcher(string rootDir, List<GitIgnoreRule> rules) {
        _rootDir = rootDir;
        _rules = rules;
    }

    public static GitIgnoreMatcher Load(string gitIgnorePath, string rootDir, bool enabled) {
        if (!enabled || !File.Exists(gitIgnorePath)) {
            return new GitIgnoreMatcher(rootDir, []);
        }

        var rules = new List<GitIgnoreRule>();

        foreach (var raw in File.ReadAllLines(gitIgnorePath)) {
            var line = raw.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal)) {
                continue;
            }

            var negated = false;
            if (line.StartsWith("!", StringComparison.Ordinal)) {
                negated = true;
                line = line[1..].Trim();
                if (string.IsNullOrWhiteSpace(line)) {
                    continue;
                }
            }

            rules.Add(new GitIgnoreRule(line, negated));
        }

        return new GitIgnoreMatcher(rootDir, rules);
    }

    public bool IsIgnored(string fullPath) {
        if (_rules.Count == 0) {
            return false;
        }

        var relative = Path.GetRelativePath(_rootDir, fullPath).Replace('\\', '/');
        var ignored = false;

        foreach (var rule in _rules) {
            if (rule.IsMatch(relative)) {
                ignored = !rule.Negated;
            }
        }

        return ignored;
    }

    private sealed record GitIgnoreRule(string Pattern, bool Negated) {
        public bool IsMatch(string relativePath) {
            var p = Pattern.Replace('\\', '/');

            if (p.StartsWith("/")) {
                p = p[1..];
            }

            if (p.EndsWith("/")) {
                var dir = p.TrimEnd('/');
                return relativePath.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase)                       || relativePath.Contains("/" + dir + "/", StringComparison.OrdinalIgnoreCase);
            }

            if (!p.Contains('/')) {
                return Wildcard(p).IsMatch(Path.GetFileName(relativePath))                       || relativePath.Split('/').Any(seg => Wildcard(p).IsMatch(seg));
            }

            return Wildcard(p).IsMatch(relativePath);
        }

        private static Regex Wildcard(string pattern) {
            var regex = "^" + Regex.Escape(pattern)                .Replace(@"\*", ".*")                .Replace(@"\?", ".") + "$";

            return new Regex(regex, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }
    }
}