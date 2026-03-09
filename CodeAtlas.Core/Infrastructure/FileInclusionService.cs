using CodeAtlas.Core.Models;
using System.Collections.Concurrent;

namespace CodeAtlas.Core.Infrastructure;

internal sealed class FileInclusionService {
    private static readonly HashSet<string> DefaultExcludedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git",
        ".vs",
        "bin",
        "obj",
        "node_modules",
        "packages"
    };

    private readonly string _solutionDir;
    private readonly AnalyzerOptions _options;
    private readonly GitIgnoreMatcher _gitIgnoreMatcher;

    // 同じパスへの判定を何度も繰り返さない
    private readonly ConcurrentDictionary<string, bool> _includeCache = new(StringComparer.OrdinalIgnoreCase);

    public FileInclusionService(
        string solutionDir,
        AnalyzerOptions options,
        GitIgnoreMatcher gitIgnoreMatcher) {
        _solutionDir = solutionDir;
        _options = options;
        _gitIgnoreMatcher = gitIgnoreMatcher;
    }

    public bool ShouldIncludeFile(string fullPath) {
        fullPath = Path.GetFullPath(fullPath);
        return _includeCache.GetOrAdd(fullPath, EvaluateShouldIncludeFile);
    }

    private bool EvaluateShouldIncludeFile(string fullPath) {
        var ext = Path.GetExtension(fullPath);

        if (!_options.IncludeExtensions.Contains(ext)) {
            return false;
        }

        if (PathRules.IsExcludedDirectory(fullPath, _options.ExcludeDirectories)) {
            return false;
        }

        if (PathRules.IsExcludedFilePattern(Path.GetFileName(fullPath), _options.ExcludeFilePatterns)) {
            return false;
        }

        if (_gitIgnoreMatcher.IsIgnored(fullPath)) {
            return false;
        }

        return true;
    }

    public string GetRelativePath(string fullPath)
        => Path.GetRelativePath(_solutionDir, Path.GetFullPath(fullPath));

    public NonCodeFileAnalysisResult CreateNonCodeFileResult(string fullPath) {
        fullPath = Path.GetFullPath(fullPath);

        return new NonCodeFileAnalysisResult {
            FilePath = fullPath,
            RelativeFilePath = GetRelativePath(fullPath),
            FileName = Path.GetFileName(fullPath),
            Content = File.ReadAllText(fullPath)
        };
    }

    public IEnumerable<string> EnumerateProjectLocalFiles(string projectPath) {
        var projectDir = Path.GetDirectoryName(projectPath);
        if (projectDir is null || !Directory.Exists(projectDir)) {
            yield break;
        }

        var pending = new Stack<string>();
        pending.Push(Path.GetFullPath(projectDir));

        while (pending.Count > 0) {
            var currentDir = pending.Pop();

            IEnumerable<string> subDirectories;
            try {
                subDirectories = Directory.EnumerateDirectories(currentDir);
            } catch {
                continue;
            }

            foreach (var subDirectory in subDirectories) {
                if (ShouldSkipDirectory(subDirectory)) {
                    continue;
                }

                pending.Push(subDirectory);
            }

            IEnumerable<string> files;
            try {
                files = Directory.EnumerateFiles(currentDir);
            } catch {
                continue;
            }

            foreach (var file in files) {
                var full = Path.GetFullPath(file);
                if (!ShouldIncludeFile(full)) {
                    continue;
                }

                yield return full;
            }
        }
    }

    private bool ShouldSkipDirectory(string fullDirectoryPath) {
        var name = Path.GetFileName(fullDirectoryPath);
        if (string.IsNullOrWhiteSpace(name)) {
            return false;
        }

        if (DefaultExcludedDirectoryNames.Contains(name)) {
            return true;
        }

        // 既存の ExcludeDirectories ルールも尊重
        if (PathRules.IsExcludedDirectory(fullDirectoryPath, _options.ExcludeDirectories)) {
            return true;
        }

        // .gitignore 上でディレクトリごと無視されるなら潜らない
        if (_gitIgnoreMatcher.IsIgnored(fullDirectoryPath)) {
            return true;
        }

        return false;
    }
}