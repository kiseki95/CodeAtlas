using CodeAtlas.Core.Models;

namespace CodeAtlas.Core;

internal sealed class AnalyzerOptions {
    public int MaxCharsPerChunk { get; set; } = 120_000;
    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;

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
    public int MaxDegreeOfParallelism { get; set; } = Math.Max(1, Environment.ProcessorCount / 2);
    public SnapshotDiffMode SnapshotDiffMode { get; set; } = SnapshotDiffMode.None;
    public string? BaselineSnapshotPath { get; set; }

    public bool IncludeChangedFileContent { get; set; } = true;
    public bool IncludeDeletedFileEntries { get; set; } = true;
    public bool RequireBaselineSnapshot { get; set; } = true;

    public bool IsSnapshotDiffMode => SnapshotDiffMode != SnapshotDiffMode.None;

    public static AnalyzerOptions CreateDefault(string solutionPath) {
        var options = new AnalyzerOptions();

        options.IncludeExtensions.UnionWith(new[]
        {
            ".cs", ".csproj", ".sln", ".json", ".config", ".props", ".targets", ".md"
        });

        options.CodeExtensions.UnionWith(new[]
        {
            ".cs"
        });

        options.ExcludeDirectories.UnionWith(new[]
        {
            "bin", "obj", ".vs", "packages", "node_modules", "TestResults"
        });

        options.ExcludeFilePatterns.AddRange(new[]
        {
            "*.Designer.cs",
            "*.designer.cs",
            "*.g.cs",
            "*.g.i.cs",
            "*.generated.cs",
            "*.AssemblyInfo.cs",
            "*.user",
            "*.suo",
            "*.cache",
            "*.pdb",
            "*.dll",
            "*.exe",
            "*.png",
            "*.jpg",
            "*.jpeg",
            "*.gif",
            "*.ico",
            "*.bmp",
            "*.webp",
            "*.zip",
            "*.7z",
            "*.pdf"
        });

        options.LayerRules.AddRange(new[]
        {
            new LayerRule("Domain", Array.Empty<string>()),
            new LayerRule("Application", new[] { "Domain" }),
            new LayerRule("Infrastructure", new[] { "Application", "Domain" }),
            new LayerRule("Presentation", new[] { "Application", "Domain" }),
            new LayerRule("Api", new[] { "Application", "Domain" }),
            new LayerRule("Web", new[] { "Application", "Domain" }),
            new LayerRule("UI", new[] { "Application", "Domain" }),
            new LayerRule("Tests", null)
        });

        return options;
    }
}