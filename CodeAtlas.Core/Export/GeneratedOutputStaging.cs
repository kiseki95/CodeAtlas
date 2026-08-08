namespace CodeAtlas.Core.Export;

internal sealed class GeneratedOutputStaging : IDisposable {
    private readonly string _targetDirectory;
    private bool _published;

    private GeneratedOutputStaging(string targetDirectory) {
        _targetDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(targetDirectory));
        var parentDirectory = Path.GetDirectoryName(_targetDirectory) ?? throw new InvalidOperationException("出力先の親ディレクトリを取得できません。");
        Directory.CreateDirectory(parentDirectory);
        var directoryName = Path.GetFileName(_targetDirectory);
        DirectoryPath = Path.Combine(parentDirectory, $".{directoryName}.staging-{Guid.NewGuid():N}");
        Directory.CreateDirectory(DirectoryPath);
    }

    public string DirectoryPath { get; }

    public static GeneratedOutputStaging Create(string targetDirectory) => new(targetDirectory);

    public IReadOnlyList<string> Publish(IReadOnlyList<string> stagingPaths) {
        var publishedPaths = stagingPaths.Select(GetPublishedPath).ToArray();
        var parentDirectory = Path.GetDirectoryName(_targetDirectory)!;
        var directoryName = Path.GetFileName(_targetDirectory);
        var backupDirectory = Path.Combine(parentDirectory, $".{directoryName}.backup-{Guid.NewGuid():N}");
        var targetMoved = false;

        try {
            if (Directory.Exists(_targetDirectory)) {
                Directory.Move(_targetDirectory, backupDirectory);
                targetMoved = true;
            }

            Directory.Move(DirectoryPath, _targetDirectory);
            _published = true;
        } catch (Exception publishException) when (publishException is IOException or UnauthorizedAccessException) {
            if (targetMoved && !Directory.Exists(_targetDirectory) && Directory.Exists(backupDirectory)) {
                try {
                    Directory.Move(backupDirectory, _targetDirectory);
                } catch (Exception rollbackException) when (rollbackException is IOException or UnauthorizedAccessException) {
                    throw new AggregateException("出力の発行と旧出力へのロールバックに失敗しました。", publishException, rollbackException);
                }
            }

            throw;
        }

        TryDeleteDirectory(backupDirectory);
        return publishedPaths;
    }

    public void Dispose() {
        if (!_published) {
            TryDeleteDirectory(DirectoryPath);
        }
    }

    private string GetPublishedPath(string stagingPath) {
        stagingPath = Path.GetFullPath(stagingPath);
        var relativePath = Path.GetRelativePath(DirectoryPath, stagingPath);
        if (Path.IsPathRooted(relativePath) || relativePath.StartsWith("..", StringComparison.Ordinal)) {
            throw new InvalidOperationException($"ステージング外のファイルは発行できません: {stagingPath}");
        }

        return Path.Combine(_targetDirectory, relativePath);
    }

    private static void TryDeleteDirectory(string directory) {
        try {
            if (!Directory.Exists(directory)) {
                return;
            }

            foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) {
                File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
            }
            Directory.Delete(directory, true);
        } catch (DirectoryNotFoundException) {
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}
