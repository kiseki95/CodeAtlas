using CodeAtlas.Core.Models;
using CodeAtlas.Web.Models;

namespace CodeAtlas.Web.Services;

internal static class AnalysisRunRequestFactory {
    public static AnalyzerRunRequest Create(AnalysisFormModel model, IEnumerable<ProjectSelectionItem> projects, SnapshotDiffMode snapshotDiffMode) => new() {
        SolutionPath = model.SolutionPath.Trim(),
        OutputDirectory = model.OutputDirectory.Trim(),
        AdditionalReviewRequirements = string.IsNullOrWhiteSpace(model.AdditionalReviewRequirements) ? null : model.AdditionalReviewRequirements.Trim(),
        UseGitIgnore = model.UseGitIgnore,
        MaskSecrets = model.MaskSecrets,
        IncludeFormDesignerFiles = model.IncludeFormDesignerFiles,
        OutputDetailMode = model.OutputDetailMode,
        MaxCharsPerChunk = model.MaxCharsPerChunk,
        ZipOutputMode = model.ZipOutputMode,
        ProjectExportScope = model.ProjectExportScope,
        SelectedProjectPaths = SelectProjectPaths(model.ProjectExportScope, projects),
        IncludeReferencedProjects = model.IncludeReferencedProjects,
        EnableTokenCompression = model.EnableTokenCompression,
        TargetModel = model.TargetModel,
        SnapshotDiffMode = snapshotDiffMode,
        IncludeChangedFileContent = true,
        IncludeDeletedFileEntries = true,
        RequireBaselineSnapshot = snapshotDiffMode != SnapshotDiffMode.None
    };

    private static string[] SelectProjectPaths(ProjectExportScope scope, IEnumerable<ProjectSelectionItem> projects) => scope == ProjectExportScope.SelectedProjects
        ? projects.Where(project => project.Selected && project.Exists).Select(project => project.ProjectPath).ToArray()
        : [];
}
