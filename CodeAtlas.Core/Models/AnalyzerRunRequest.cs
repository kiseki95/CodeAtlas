namespace CodeAtlas.Core.Models;

public sealed class AnalyzerRunRequest {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public string? AdditionalReviewRequirements { get; set; }

    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;
    public bool IncludeFormDesignerFiles { get; set; }
    public bool EnableAnalysisCache { get; set; } = true;
    public MarkdownDetailMode OutputDetailMode { get; set; } = MarkdownDetailMode.Full;
    public int ReviewFullSourceRiskThreshold { get; set; } = 10;
    public int MaxCharsPerChunk { get; set; } = 120_000;
    public ZipOutputMode ZipOutputMode { get; set; } = ZipOutputMode.None;

    public ProjectExportScope ProjectExportScope { get; set; } = ProjectExportScope.LoadedProjectsOnly;
    public IReadOnlyCollection<string> SelectedProjectPaths { get; set; } = [];

    public bool IncludeReferencedProjects { get; set; }

    public SnapshotDiffMode SnapshotDiffMode { get; set; } = SnapshotDiffMode.None;

    public string? BaselineSnapshotPath { get; set; }

    public bool IncludeChangedFileContent { get; set; } = true;
    public bool IncludeDeletedFileEntries { get; set; } = true;
    public bool RequireBaselineSnapshot { get; set; } = true;

    public bool EnableTokenCompression { get; set; } = true;
    public OpenAiTargetModel TargetModel { get; set; } = OpenAiTargetModel.Gpt55;

    public int CompressionMinimumOccurrenceCount { get; set; } = 3;
    public int CompressionMinimumEntryTokenSavings { get; set; } = 4;
    public int CompressionMinimumTotalTokenSavings { get; set; } = 64;
    public double CompressionMinimumSavingsRatio { get; set; } = 0.015;
}
