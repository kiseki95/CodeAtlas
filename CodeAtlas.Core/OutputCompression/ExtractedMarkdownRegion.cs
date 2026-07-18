namespace CodeAtlas.Core.OutputCompression;

internal enum MarkdownRegionKind {
    CSharpCode = 0,
    NamespaceDependencyMap = 1,
    ClassDependencyMap = 2
}

internal sealed class ExtractedMarkdownRegion {
    public required string DocumentId { get; init; }
    public required string SourceFilePath { get; init; }
    public required string RelativeSourcePath { get; init; }
    public required MarkdownRegionKind Kind { get; init; }

    public required int RegionIndex { get; init; }
    public required int ContentStart { get; init; }
    public required int ContentLength { get; init; }
    public required string Content { get; init; }
}
