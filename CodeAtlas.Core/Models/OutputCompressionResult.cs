namespace CodeAtlas.Core.Models;

internal sealed class OutputCompressionResult {
    public bool IsEnabled { get; init; }
    public bool IsCompressed { get; init; }
    public string? FailureReason { get; init; }
    public string TargetModel { get; init; } = "";
    public string TokenizerEncoding { get; init; } = "";

    public IReadOnlyList<string> ArchiveFilePaths { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> GeneratedArtifactPaths { get; init; } =
        Array.Empty<string>();

    public int SourceFileCount { get; init; }
    public int CSharpBlockCount { get; init; }
    public int DependencyMapBlockCount { get; init; }
    public int CandidateCount { get; init; }
    public int DiagnosticCount { get; init; }
    public int DictionaryEntryCount { get; init; }

    public int OriginalTokenCount { get; init; }
    public int CompressedTokenCount { get; init; }
    public int DictionaryTokenCount { get; init; }
    public int SavedTokenCount { get; init; }
    public double SavingsRatio { get; init; }
}
