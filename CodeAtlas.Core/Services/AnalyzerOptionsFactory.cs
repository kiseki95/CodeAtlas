using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

internal static class AnalyzerOptionsFactory {
    public static AnalyzerOptions Create(AnalyzerRunRequest request) {
        var options = CreateDefault();

        options.UseGitIgnore = request.UseGitIgnore;
        options.MaskSecrets = request.MaskSecrets;
        options.IncludeFormDesignerFiles = request.IncludeFormDesignerFiles;
        options.EnableAnalysisCache = request.EnableAnalysisCache;
        options.OutputDetailMode = request.OutputDetailMode;
        options.ReviewFullSourceRiskThreshold = request.ReviewFullSourceRiskThreshold;
        options.MaxCharsPerChunk = request.MaxCharsPerChunk;
        options.AdditionalReviewRequirements = request.AdditionalReviewRequirements;

        options.ProjectExportScope = request.ProjectExportScope;
        options.IncludeReferencedProjects = request.IncludeReferencedProjects;

        options.SnapshotDiffMode = request.SnapshotDiffMode;
        options.BaselineSnapshotPath = request.BaselineSnapshotPath;
        options.IncludeChangedFileContent = request.IncludeChangedFileContent;
        options.IncludeDeletedFileEntries = request.IncludeDeletedFileEntries;
        options.RequireBaselineSnapshot = request.RequireBaselineSnapshot;

        foreach (var projectPath in request.SelectedProjectPaths) {
            if (string.IsNullOrWhiteSpace(projectPath)) {
                continue;
            }

            options.SelectedProjectPaths.Add(Path.GetFullPath(projectPath));
        }

        return options;
    }

    private static AnalyzerOptions CreateDefault() {
        var options = new AnalyzerOptions();
        options.IncludeExtensions.UnionWith([".cs", ".csproj", ".json", ".config", ".props", ".targets", ".md"]);
        options.IncludeExtensions.UnionWith(SolutionFileSupport.Extensions);
        options.CodeExtensions.Add(".cs");
        options.ExcludeDirectories.UnionWith(["bin", "obj", ".vs", "packages", "node_modules", "TestResults"]);
        options.ExcludeFilePatterns.AddRange([
            "*.Designer.cs", "*.g.cs", "*.g.i.cs", "*.generated.cs", "*.AssemblyInfo.cs", "*.user", "*.suo", "*.cache", "*.pdb", "*.dll", "*.exe",
            "*.png", "*.jpg", "*.jpeg", "*.gif", "*.ico", "*.bmp", "*.webp", "*.zip", "*.7z", "*.pdf"
        ]);
        options.LayerRules.AddRange([
            new LayerRule("Domain", []),
            new LayerRule("Application", ["Domain"]),
            new LayerRule("Infrastructure", ["Application", "Domain"]),
            new LayerRule("Presentation", ["Application", "Domain"]),
            new LayerRule("Api", ["Application", "Domain"]),
            new LayerRule("Web", ["Application", "Domain"]),
            new LayerRule("UI", ["Application", "Domain"]),
            new LayerRule("Tests", null)
        ]);
        return options;
    }
}
