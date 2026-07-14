using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Snapshot;

internal static class CodeAtlasSnapshotComparer {
    public static SnapshotDiffResult Compare(
        CodeAtlasSnapshot? baseline,
        CodeAtlasSnapshot current) {
        var result = new SnapshotDiffResult {
            BaselineSnapshot = baseline,
            CurrentSnapshot = current
        };

        if (baseline is null) {
            foreach (var file in current.Files
                         .OrderBy(x => BuildFileKey(x), StringComparer.OrdinalIgnoreCase)) {
                result.Files.Add(new SnapshotDiffFile {
                    RelativePath = file.RelativePath,
                    ProjectName = file.ProjectName,
                    ChangeKind = SnapshotChangeKind.Added,
                    CurrentHash = file.ContentHash,
                    ExistsInCurrentSource = true
                });
            }

            return result;
        }

        var previousByKey = baseline.Files
            .ToDictionary(
                BuildFileKey,
                x => x,
                StringComparer.OrdinalIgnoreCase);

        var currentByKey = current.Files
            .ToDictionary(
                BuildFileKey,
                x => x,
                StringComparer.OrdinalIgnoreCase);

        foreach (var currentFile in currentByKey.Values
                     .OrderBy(x => BuildFileKey(x), StringComparer.OrdinalIgnoreCase)) {
            var key = BuildFileKey(currentFile);

            if (!previousByKey.TryGetValue(key, out var previousFile)) {
                result.Files.Add(new SnapshotDiffFile {
                    RelativePath = currentFile.RelativePath,
                    ProjectName = currentFile.ProjectName,
                    ChangeKind = SnapshotChangeKind.Added,
                    CurrentHash = currentFile.ContentHash,
                    ExistsInCurrentSource = true
                });

                continue;
            }

            var changeKind = string.Equals(
                previousFile.ContentHash,
                currentFile.ContentHash,
                StringComparison.OrdinalIgnoreCase)
                ? SnapshotChangeKind.Unchanged
                : SnapshotChangeKind.Modified;

            result.Files.Add(new SnapshotDiffFile {
                RelativePath = currentFile.RelativePath,
                ProjectName = currentFile.ProjectName,
                ChangeKind = changeKind,
                PreviousHash = previousFile.ContentHash,
                CurrentHash = currentFile.ContentHash,
                ExistsInCurrentSource = true
            });
        }

        foreach (var previousFile in previousByKey.Values
                     .OrderBy(x => BuildFileKey(x), StringComparer.OrdinalIgnoreCase)) {
            var key = BuildFileKey(previousFile);

            if (currentByKey.ContainsKey(key)) {
                continue;
            }

            result.Files.Add(new SnapshotDiffFile {
                RelativePath = previousFile.RelativePath,
                ProjectName = previousFile.ProjectName,
                ChangeKind = SnapshotChangeKind.Deleted,
                PreviousHash = previousFile.ContentHash,
                ExistsInCurrentSource = false
            });
        }

        return result;
    }

    internal static string BuildFileKey(
        string? projectName,
        string relativePath) {
        return $"{projectName ?? ""}\0{Normalize(relativePath)}";
    }

    private static string BuildFileKey(FileSnapshot file)
        => BuildFileKey(file.ProjectName, file.RelativePath);

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
