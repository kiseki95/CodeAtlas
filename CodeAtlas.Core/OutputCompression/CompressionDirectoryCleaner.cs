namespace CodeAtlas.Core.OutputCompression;

internal static class CompressionDirectoryCleaner {
    private const int MaximumAttempts = 4;

    public static void Delete(string directory) {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++) {
            if (!Directory.Exists(directory)) {
                return;
            }

            try {
                ClearReadOnlyAttributes(directory);
                Directory.Delete(directory, recursive: true);
                return;
            } catch (Exception ex) when (
                attempt < MaximumAttempts &&
                ex is IOException or UnauthorizedAccessException) {
                Thread.Sleep(100 * attempt);
            }
        }
    }

    public static void TryDelete(string directory) {
        try {
            Delete(directory);
        } catch (IOException) {
            // Best-effort cleanup; the next run retries before writing.
        } catch (UnauthorizedAccessException) {
            // Cleanup must not hide the original compression failure.
        }
    }

    private static void ClearReadOnlyAttributes(string directory) {
        foreach (var path in Directory.EnumerateFileSystemEntries(
                     directory,
                     "*",
                     SearchOption.AllDirectories)) {
            TryClearReadOnlyAttribute(path);
        }

        TryClearReadOnlyAttribute(directory);
    }

    private static void TryClearReadOnlyAttribute(string path) {
        try {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReadOnly) != 0) {
                File.SetAttributes(
                    path,
                    attributes & ~FileAttributes.ReadOnly);
            }
        } catch (FileNotFoundException) {
            // A synchronizer may remove an entry during enumeration.
        } catch (DirectoryNotFoundException) {
            // A synchronizer may remove an entry during enumeration.
        }
    }
}
