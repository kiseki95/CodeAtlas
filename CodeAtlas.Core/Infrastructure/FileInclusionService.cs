using CodeAtlas.Core.Models;
using System.Collections.Concurrent;

namespace CodeAtlas.Core.Infrastructure;

internal sealed class FileInclusionService {
    private const string DesignerFileSuffix = ".Designer.cs";
    private static readonly HashSet<string>
        AlwaysExcludedDirectoryNames = new([".git"], StringComparer.OrdinalIgnoreCase);

    private readonly string _solutionDir;
    private readonly AnalyzerOptions _options;
    private readonly GitIgnoreMatcher _gitIgnoreMatcher;

    // 同じパスへの判定を何度も繰り返さない
    private readonly ConcurrentDictionary<string, bool> _includeCache = new(StringComparer.OrdinalIgnoreCase);

    public FileInclusionService(string solutionDir, AnalyzerOptions options, GitIgnoreMatcher gitIgnoreMatcher) {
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

        if (PathRules.IsExcludedFilePattern(Path.GetFileName(fullPath), _options.ExcludeFilePatterns) && !IsIncludedFormDesignerFile(fullPath)) {
            return false;
        }

        if (_gitIgnoreMatcher.IsIgnored(fullPath)) {
            return false;
        }

        return true;
    }

    private bool IsIncludedFormDesignerFile(string fullPath) {
        if (!_options.IncludeFormDesignerFiles || !fullPath.EndsWith(DesignerFileSuffix, StringComparison.OrdinalIgnoreCase)) return false;
        var codeBehindPath = fullPath[..^DesignerFileSuffix.Length] + ".cs";
        return File.Exists(codeBehindPath);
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

            foreach (var subDirectory in EnumerateDirectories(currentDir)) {
                if (ShouldSkipDirectory(subDirectory)) {
                    continue;
                }

                pending.Push(subDirectory);
            }

            foreach (var file in EnumerateFiles(currentDir)) {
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

        if (AlwaysExcludedDirectoryNames.Contains(name)) {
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

    private static IReadOnlyList<string> EnumerateDirectories(string directory) {
        return EnumerateSafely(() => Directory.GetDirectories(directory));
    }

    private static IReadOnlyList<string> EnumerateFiles(string directory) {
        return EnumerateSafely(() => Directory.GetFiles(directory));
    }

    private static IReadOnlyList<string> EnumerateSafely(Func<string[]> enumerate) {
        try {
            return enumerate();
        } catch (IOException) {
            return Array.Empty<string>();
        } catch (UnauthorizedAccessException) {
            return Array.Empty<string>();
        }
    }
}
