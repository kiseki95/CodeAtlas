namespace CodeAtlas.Core.Models;

public sealed class SnapshotDiffResult {
    public CodeAtlasSnapshot? BaselineSnapshot { get; set; }
    public CodeAtlasSnapshot CurrentSnapshot { get; set; } = new();
    public List<SnapshotDiffFile> Files { get; set; } = [];

    public IEnumerable<SnapshotDiffFile> ChangedFiles => Files.Where(x => x.ChangeKind != SnapshotChangeKind.Unchanged);
}