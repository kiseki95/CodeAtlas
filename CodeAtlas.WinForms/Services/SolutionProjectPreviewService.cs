using CodeAtlas.Core.Services;
using CodeAtlas.WinForms.Models;

namespace CodeAtlas.WinForms.Services;

internal sealed class SolutionProjectPreviewService {
    private readonly SolutionProjectReader _reader = new();

    public IReadOnlyList<ProjectSelectionItem> LoadProjects(string solutionPath) => _reader.Read(solutionPath).Select(entry => new ProjectSelectionItem {
        ProjectName = entry.ProjectName,
        ProjectPath = entry.ProjectPath,
        RelativeProjectPath = entry.RelativeProjectPath,
        Exists = entry.Exists
    }).ToArray();
}
