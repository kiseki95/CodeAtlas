using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

internal static class AnalyzerOptionsFactory {
    public static AnalyzerOptions Create(AnalyzerRunRequest request) {
        var options = AnalyzerOptions.CreateDefault();

        options.UseGitIgnore = request.UseGitIgnore;
        options.MaskSecrets = request.MaskSecrets;
        options.IncludeFormDesignerFiles = request.IncludeFormDesignerFiles;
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
}
