namespace CodeAtlas.Core.OutputCompression;

internal sealed class ExtractedCSharpBlock {
    public required string DocumentId { get; init; }
    public required string SourceFilePath { get; init; }
    public required string RelativeSourcePath { get; init; }

    public required int BlockIndex { get; init; }
    public required int ContentStart { get; init; }
    public required int ContentLength { get; init; }

    public required string Content { get; init; }
}
