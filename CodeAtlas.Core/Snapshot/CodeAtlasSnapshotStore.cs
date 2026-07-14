using System.Text.Json;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Snapshot;

internal static class CodeAtlasSnapshotStore {
    private static readonly JsonSerializerOptions JsonOptions = new() {
        WriteIndented = true
    };

    public static string GetMetadataDirectory(string outputRootDirectory)
        => Path.Combine(outputRootDirectory, "metadata");

    public static string GetSnapshotsDirectory(string outputRootDirectory)
        => Path.Combine(GetMetadataDirectory(outputRootDirectory), "snapshots");

    public static string GetLatestSnapshotPath(string outputRootDirectory)
        => Path.Combine(
            GetMetadataDirectory(outputRootDirectory),
            "CodeAtlas.snapshot.latest.json");

    public static Task<CodeAtlasSnapshot?> TryLoadLatestAsync(
        string outputRootDirectory,
        CancellationToken cancellationToken = default) {
        return TryLoadAsync(
            GetLatestSnapshotPath(outputRootDirectory),
            cancellationToken);
    }

    public static async Task<CodeAtlasSnapshot?> TryLoadAsync(
        string? snapshotPath,
        CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(snapshotPath) ||
            !File.Exists(snapshotPath)) {
            return null;
        }

        await using var stream = File.OpenRead(snapshotPath);

        try {
            return await JsonSerializer.DeserializeAsync<CodeAtlasSnapshot>(
                stream,
                JsonOptions,
                cancellationToken);
        } catch (JsonException ex) {
            throw new InvalidOperationException(
                $"スナップショットファイルを読み込めません: {snapshotPath}",
                ex);
        }
    }

    public static async Task<string> StageHistoryAsync(
        CodeAtlasSnapshot snapshot,
        string outputRootDirectory,
        CancellationToken cancellationToken = default) {
        var snapshotsDirectory = GetSnapshotsDirectory(outputRootDirectory);
        Directory.CreateDirectory(snapshotsDirectory);

        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var historyPath = Path.Combine(
            snapshotsDirectory,
            $"CodeAtlas.snapshot.{timestamp}.json");

        await WriteAtomicAsync(
            snapshot,
            historyPath,
            cancellationToken);

        return historyPath;
    }

    public static async Task<string> PromoteToLatestAsync(
        string stagedSnapshotPath,
        string outputRootDirectory,
        CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(stagedSnapshotPath) ||
            !File.Exists(stagedSnapshotPath)) {
            throw new FileNotFoundException(
                "確定対象のスナップショットが見つかりません。",
                stagedSnapshotPath);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var metadataDirectory = GetMetadataDirectory(outputRootDirectory);
        Directory.CreateDirectory(metadataDirectory);

        var latestPath = GetLatestSnapshotPath(outputRootDirectory);
        var temporaryPath = Path.Combine(
            metadataDirectory,
            $".CodeAtlas.snapshot.{Guid.NewGuid():N}.tmp");

        try {
            await using (var source = File.OpenRead(stagedSnapshotPath))
            await using (var destination = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true)) {
                await source.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }

            File.Move(
                temporaryPath,
                latestPath,
                overwrite: true);

            return latestPath;
        } finally {
            if (File.Exists(temporaryPath)) {
                File.Delete(temporaryPath);
            }
        }
    }

    private static async Task WriteAtomicAsync(
        CodeAtlasSnapshot snapshot,
        string finalPath,
        CancellationToken cancellationToken) {
        var directory = Path.GetDirectoryName(finalPath)
            ?? throw new InvalidOperationException(
                "スナップショット出力先ディレクトリを取得できません。");

        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(finalPath)}.{Guid.NewGuid():N}.tmp");

        try {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true)) {
                await JsonSerializer.SerializeAsync(
                    stream,
                    snapshot,
                    JsonOptions,
                    cancellationToken);

                await stream.FlushAsync(cancellationToken);
            }

            File.Move(
                temporaryPath,
                finalPath,
                overwrite: false);
        } finally {
            if (File.Exists(temporaryPath)) {
                File.Delete(temporaryPath);
            }
        }
    }
}
