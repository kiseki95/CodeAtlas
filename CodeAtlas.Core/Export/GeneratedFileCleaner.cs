namespace CodeAtlas.Core.Export;

internal static class GeneratedFileCleaner {
    private const int MaximumDeleteAttempts = 4;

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

    public static void DeleteDirectory(string directory) {
        for (var attempt = 1; attempt <= MaximumDeleteAttempts; attempt++) {
            if (!Directory.Exists(directory)) {
                return;
            }

            try {
                foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) {
                    ClearReadOnlyAttribute(path);
                }

                Directory.Delete(directory, recursive: true);
                return;
            } catch (Exception ex) when (attempt < MaximumDeleteAttempts && ex is IOException or UnauthorizedAccessException) {
                Thread.Sleep(100 * attempt);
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
