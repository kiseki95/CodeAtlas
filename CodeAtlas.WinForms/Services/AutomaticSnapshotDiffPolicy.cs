using CodeAtlas.Core.Models;

namespace CodeAtlas.WinForms.Services;

internal sealed class AutomaticSnapshotDiffPolicy {
    public SnapshotDiffMode Resolve(string outputDirectory) {
        if (string.IsNullOrWhiteSpace(outputDirectory)) {
            return SnapshotDiffMode.None;
        }

        var latestSnapshotPath = GetLatestSnapshotPath(outputDirectory);

        return File.Exists(latestSnapshotPath) ? SnapshotDiffMode.AgainstPreviousOutput : SnapshotDiffMode.None;
    }

    public string GetLatestSnapshotPath(string outputDirectory) => CodeAtlas.Core.Export.OutputLayout.ResolveLatestSnapshotPath(Path.GetFullPath(outputDirectory));
}
