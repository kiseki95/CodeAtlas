using System.Text;

namespace CodeAtlas.Core.Export;

internal static class GeneratedTextFileWriter {
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    public static string Write(string directory, string fileName, StringBuilder content) {
        return Write(Path.Combine(directory, fileName), content.ToString());
    }

    public static string Write(string path, string content) {
        var temporaryPath = CreateTemporaryPath(path);
        try {
            File.WriteAllText(temporaryPath, content, Utf8WithoutBom);
            File.Move(temporaryPath, path, true);
            return path;
        } finally {
            TryDelete(temporaryPath);
        }
    }

    public static async Task<string> WriteAsync(string path, string content, CancellationToken cancellationToken = default) {
        var temporaryPath = CreateTemporaryPath(path);
        try {
            await File.WriteAllTextAsync(temporaryPath, content, Utf8WithoutBom, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path, true);
            return path;
        } finally {
            TryDelete(temporaryPath);
        }
    }

    public static async Task<string> WriteAsync(string path, Action<TextWriter> writeContent, CancellationToken cancellationToken = default) {
        var temporaryPath = CreateTemporaryPath(path);
        try {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65_536, FileOptions.Asynchronous | FileOptions.SequentialScan))
            await using (var writer = new StreamWriter(stream, Utf8WithoutBom, 65_536)) {
                writeContent(writer);
                await writer.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path, true);
            return path;
        } finally {
            TryDelete(temporaryPath);
        }
    }

    private static string CreateTemporaryPath(string path) => $"{path}.{Guid.NewGuid():N}.tmp";

    private static void TryDelete(string path) {
        try {
            File.Delete(path);
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
