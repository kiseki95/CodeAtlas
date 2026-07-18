namespace CodeAtlas.Core.Export;

internal static class GeneratedFileCleaner {
    public static void DeleteTopLevelFiles(string directory, params string[] searchPatterns) {
        if (!Directory.Exists(directory)) {
            return;
        }

        foreach (var pattern in searchPatterns) {
            foreach (var path in Directory.EnumerateFiles(directory, pattern, SearchOption.TopDirectoryOnly)) {
                ClearReadOnlyAttribute(path);
                File.Delete(path);
            }
        }
    }

    private static void ClearReadOnlyAttribute(string path) {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReadOnly) != 0) {
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        }
    }
}