namespace CodeAtlas.Core.Models;

public sealed class SnapshotDiffFile {
    public string RelativePath { get; set; } = "";
    public string? ProjectName { get; set; }
    public SnapshotChangeKind ChangeKind { get; set; }

    public string? PreviousHash { get; set; }
    public string? CurrentHash { get; set; }

    public bool ExistsInCurrentSource { get; set; }
}
