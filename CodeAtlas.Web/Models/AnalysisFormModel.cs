using CodeAtlas.Core.Models;

namespace CodeAtlas.Web.Models;

internal sealed class AnalysisFormModel {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public string AdditionalReviewRequirements { get; set; } = "";
    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;
    public bool IncludeFormDesignerFiles { get; set; }
    public bool EnableTokenCompression { get; set; } = true;
    public OpenAiTargetModel TargetModel { get; set; } = OpenAiTargetModel.Gpt55;
    public MarkdownDetailMode OutputDetailMode { get; set; } = MarkdownDetailMode.ReviewOptimized;
    public int MaxCharsPerChunk { get; set; } = 120_000;
    public ZipOutputMode ZipOutputMode { get; set; }
    public ProjectExportScope ProjectExportScope { get; set; } = ProjectExportScope.LoadedProjectsOnly;
    public bool IncludeReferencedProjects { get; set; }
}
