using TokenAwareDictionaryCompression.Candidates;
using TokenAwareDictionaryCompression.Documents;

namespace CodeAtlas.Core.OutputCompression;

internal sealed record CompressionSourceFile(string SourcePath, string RelativePath, IReadOnlyList<ExtractedMarkdownRegion> Regions);

internal sealed record CompressionInput(IReadOnlyList<CompressionSourceFile> SourceFiles, IReadOnlyList<SourceDocument> Documents, IReadOnlyList<ReplacementCandidate> Candidates, int DiagnosticCount, int CSharpBlockCount, int DependencyMapBlockCount);

internal sealed record CompressionOutputSourceFile(string SourcePath, string RelativePath, IReadOnlyList<CompressionOutputRegion> Regions);

internal sealed record CompressionOutputRegion(string DocumentId, string RelativeSourcePath, MarkdownRegionKind Kind, int ContentStart, int ContentLength, ulong ContentHash) {
    public static CompressionOutputRegion Create(ExtractedMarkdownRegion region) => new(region.DocumentId, region.RelativeSourcePath, region.Kind, region.ContentStart, region.ContentLength, ComputeContentHash(region.Content));

    public static ulong ComputeContentHash(ReadOnlySpan<char> content) {
        const ulong offset = 14_695_981_039_346_656_037;
        const ulong prime = 1_099_511_628_211;
        var hash = offset;
        foreach (var character in content) {
            hash ^= character;
            hash *= prime;
        }
        return hash;
    }
}

internal sealed record CompressionOutputInput(IReadOnlyList<CompressionOutputSourceFile> SourceFiles, int CandidateCount, int DiagnosticCount, int CSharpBlockCount, int DependencyMapBlockCount) {
    public static CompressionOutputInput Create(CompressionInput input) {
        var sourceFiles = input.SourceFiles.Select(file => new CompressionOutputSourceFile(file.SourcePath, file.RelativePath, file.Regions.Select(CompressionOutputRegion.Create).ToArray())).ToArray();
        return new CompressionOutputInput(sourceFiles, input.Candidates.Count, input.DiagnosticCount, input.CSharpBlockCount, input.DependencyMapBlockCount);
    }
}
