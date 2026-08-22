namespace CodeAtlas.Core.Infrastructure;

internal static class ProjectLocalFileEnumerator {
    private static readonly HashSet<string> AlwaysExcludedDirectoryNames = new([".git"], StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<string> Enumerate(string projectPath, AnalyzerOptions options, GitIgnoreMatcher gitIgnoreMatcher, Func<string, bool> shouldIncludeFile) {
        var projectDirectory = Path.GetDirectoryName(projectPath);
        if (projectDirectory is null || !Directory.Exists(projectDirectory)) yield break;

        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(Path.GetFullPath(projectDirectory));

        while (pendingDirectories.Count > 0) {
            var currentDirectory = pendingDirectories.Pop();
            foreach (var subDirectory in EnumerateSafely(Directory.GetDirectories, currentDirectory)) {
                if (!ShouldSkipDirectory(subDirectory, options, gitIgnoreMatcher)) pendingDirectories.Push(subDirectory);
            }
            foreach (var file in EnumerateSafely(Directory.GetFiles, currentDirectory)) {
                var fullPath = Path.GetFullPath(file);
                if (shouldIncludeFile(fullPath)) yield return fullPath;
            }
        }
    }

    private static bool ShouldSkipDirectory(string fullDirectoryPath, AnalyzerOptions options, GitIgnoreMatcher gitIgnoreMatcher) {
        var name = Path.GetFileName(fullDirectoryPath);
        if (string.IsNullOrWhiteSpace(name)) return false;
        return AlwaysExcludedDirectoryNames.Contains(name) || PathRules.IsExcludedDirectory(fullDirectoryPath, options.ExcludeDirectories) || gitIgnoreMatcher.IsIgnored(fullDirectoryPath);
    }

    private static IReadOnlyList<string> EnumerateSafely(Func<string, string[]> enumerate, string directory) {
        try {
            return enumerate(directory);
        } catch (IOException) {
            return [];
        } catch (UnauthorizedAccessException) {
            return [];
        }
    }
}
