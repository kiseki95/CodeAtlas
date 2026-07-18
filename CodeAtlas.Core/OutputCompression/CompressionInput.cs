using TokenAwareDictionaryCompression.Candidates;
using TokenAwareDictionaryCompression.Documents;

namespace CodeAtlas.Core.OutputCompression;

internal sealed record CompressionSourceFile(
    string SourcePath,
    string RelativePath,
    string Content,
    IReadOnlyList<ExtractedMarkdownRegion> Regions);

internal sealed record CompressionInput(
    IReadOnlyList<CompressionSourceFile> SourceFiles,
    IReadOnlyList<SourceDocument> Documents,
    IReadOnlyList<ReplacementCandidate> Candidates,
    int DiagnosticCount,
    int CSharpBlockCount,
    int DependencyMapBlockCount);
