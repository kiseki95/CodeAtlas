using System.Text.RegularExpressions;

namespace CodeAtlas.Core.Infrastructure;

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

    private sealed class GitIgnoreRule {
        public bool Negated { get; }
        private readonly Regex? _regex;
        private readonly bool _isDirectoryRule;
        private readonly string? _directory;

        public GitIgnoreRule(string pattern, bool negated) {
            Negated = negated;

            var p = pattern.Replace('\\', '/');

            if (p.StartsWith("/"))
                p = p[1..];

            if (p.EndsWith("/")) {
                _isDirectoryRule = true;
                _directory = p.TrimEnd('/');
                return;
            }

            var regex =
                "^" +
                Regex.Escape(p)
                    .Replace(@"\*", ".*")
                    .Replace(@"\?", ".") +
                "$";

            _regex = new Regex(regex, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        public bool IsMatch(string relativePath) {
            if (_isDirectoryRule) {
                return relativePath.StartsWith(_directory + "/", StringComparison.OrdinalIgnoreCase)
                    || relativePath.Contains("/" + _directory + "/", StringComparison.OrdinalIgnoreCase);
            }

            return _regex!.IsMatch(relativePath)
                || _regex.IsMatch(Path.GetFileName(relativePath));
        }
    }
}
