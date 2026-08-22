namespace CodeAtlas.Core.Models;

public sealed class AnalyzerRunResult {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";

    public string MarkdownDirectory { get; set; } = "";
    public string ArchivesDirectory { get; set; } = "";
    public string MetadataDirectory { get; set; } = "";
    public string DiffReviewDirectory { get; set; } = "";
    public string CompressedOutputDirectory { get; set; } = "";

    public int ProjectCount { get; set; }
    public int OutputFileCount { get; set; }
    public int CachedFileCount { get; set; }
    public int AnalyzedFileCount { get; set; }
    public int AnalysisCacheWriteCount { get; set; }
    public int AnalysisCacheErrorCount { get; set; }

    public string? ZipArchivePath { get; set; }

    public IReadOnlyList<string> ExportedMarkdownPaths { get; set; } =
        Array.Empty<string>();

    public IReadOnlyList<string> ExportedMetadataPaths { get; set; } =
        Array.Empty<string>();

    public IReadOnlyList<string> ExportedCompressedPaths { get; set; } =
        Array.Empty<string>();

    public bool IsTokenCompressed { get; set; }
    public string TargetModel { get; set; } = "";
    public string TokenizerEncoding { get; set; } = "";
    public int CompressionOriginalTokenCount { get; set; }
    public int CompressionCompressedTokenCount { get; set; }
    public int CompressionSavedTokenCount { get; set; }
    public double CompressionSavingsRatio { get; set; }
}
