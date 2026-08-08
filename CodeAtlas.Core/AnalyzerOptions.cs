using CodeAtlas.Core.Models;

namespace CodeAtlas.Core;

internal sealed class AnalyzerOptions {
    public int MaxCharsPerChunk { get; set; } = 120_000;
    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;
    public bool IncludeFormDesignerFiles { get; set; }
    public bool EnableAnalysisCache { get; set; } = true;
    public MarkdownDetailMode OutputDetailMode { get; set; } = MarkdownDetailMode.Full;
    public int ReviewFullSourceRiskThreshold { get; set; } = 10;

    public string? AdditionalReviewRequirements { get; set; }

    public ProjectExportScope ProjectExportScope { get; set; } = ProjectExportScope.LoadedProjectsOnly;
    public bool IncludeReferencedProjects { get; set; } = false;

    public HashSet<string> SelectedProjectPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> IncludeExtensions { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> CodeExtensions { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ExcludeDirectories { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> ExcludeFilePatterns { get; } = [];
    public List<string> AdditionalMaskRegex { get; } = [];
    public List<LayerRule> LayerRules { get; } = [];
    public int MaxDegreeOfParallelism { get; set; } = Math.Min(4, Math.Max(1, Environment.ProcessorCount / 2));
    public SnapshotDiffMode SnapshotDiffMode { get; set; } = SnapshotDiffMode.None;
    public string? BaselineSnapshotPath { get; set; }

    public bool IncludeChangedFileContent { get; set; } = true;
    public bool IncludeDeletedFileEntries { get; set; } = true;
    public bool RequireBaselineSnapshot { get; set; } = true;

    public bool IsSnapshotDiffMode => SnapshotDiffMode != SnapshotDiffMode.None;
    public bool IsReviewOptimized => OutputDetailMode == MarkdownDetailMode.ReviewOptimized;
}
