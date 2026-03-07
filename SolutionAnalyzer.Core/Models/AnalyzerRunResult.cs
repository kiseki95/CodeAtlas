namespace SolutionAnalyzer.Core.Models;

public sealed class AnalyzerRunResult {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public int ProjectCount { get; set; }
    public int OutputFileCount { get; set; }
}