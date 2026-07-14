namespace CodeAtlas.Core.Models;

internal sealed class AnalysisOutputPreparation {
    public IReadOnlyList<string> ExportedMarkdownPaths { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ExportedReviewPackagePaths { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ExportedMetadataPaths { get; init; } = Array.Empty<string>();

    public required string StagedSnapshotPath { get; init; }
    public SnapshotDiffResult? SnapshotDiff { get; init; }

    public bool IsDiffOutput => SnapshotDiff is not null;
}