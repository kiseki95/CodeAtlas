namespace CodeAtlas.Core.Models;

public sealed class AnalyzerRunResult {
    public string SolutionPath { get; set; } = "";
    public string OutputDirectory { get; set; } = "";

    public string MarkdownDirectory { get; set; } = "";
    public string ReviewPackagesDirectory { get; set; } = "";
    public string ArchivesDirectory { get; set; } = "";

    public int ProjectCount { get; set; }
    public int OutputFileCount { get; set; }

    public string? ZipArchivePath { get; set; }

    public IReadOnlyList<string> ExportedMarkdownPaths { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> ExportedReviewPackagePaths { get; set; } = Array.Empty<string>();
}