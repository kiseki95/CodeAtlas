namespace SolutionAnalyzer.Core.Services;

internal static class ReviewRequirementsLoader {
    public static string? Load(string? filePath) {
        if (string.IsNullOrWhiteSpace(filePath)) {
            return null;
        }

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath)) {
            throw new FileNotFoundException("レビュー要件ファイルが見つかりません", fullPath);
        }

        return File.ReadAllText(fullPath);
    }
}