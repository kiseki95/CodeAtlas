namespace SolutionAnalyzer.Core.Models;

public sealed class AnalyzerRunRequest {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public string? ReviewRequirementsFilePath { get; set; }

    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;
    public int MaxCharsPerChunk { get; set; } = 120_000;
}
