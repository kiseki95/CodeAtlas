namespace CodeAtlas.Web.Services;

internal sealed class RecentSolutionHistory {
    private const int MaximumCount = 10;
    private readonly List<string> _paths = [];

    public IReadOnlyList<string> Paths => _paths;
    public int Count => _paths.Count;

    public void Restore(UserPreferences preferences) {
        foreach (var path in (preferences.RecentSolutionPaths ?? []).AsEnumerable().Reverse()) {
            if (IsAvailable(path)) Remember(path);
        }
        if (IsAvailable(preferences.SolutionPath)) Remember(preferences.SolutionPath);
    }

    public void Remember(string solutionPath) {
        var fullPath = Path.GetFullPath(solutionPath);
        _paths.RemoveAll(path => string.Equals(path, fullPath, StringComparison.OrdinalIgnoreCase));
        _paths.Insert(0, fullPath);
        if (_paths.Count > MaximumCount) _paths.RemoveRange(MaximumCount, _paths.Count - MaximumCount);
    }

    public bool Remove(string solutionPath) => _paths.RemoveAll(path => string.Equals(path, solutionPath, StringComparison.OrdinalIgnoreCase)) > 0;

    private static bool IsAvailable(string? solutionPath) => !string.IsNullOrWhiteSpace(solutionPath) && File.Exists(solutionPath);
}
