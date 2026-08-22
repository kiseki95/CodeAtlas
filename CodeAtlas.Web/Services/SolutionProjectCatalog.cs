using CodeAtlas.Core.Services;
using CodeAtlas.Web.Models;

namespace CodeAtlas.Web.Services;

public sealed class SolutionProjectCatalog {
    private readonly SolutionProjectReader _reader = new();

    public IReadOnlyList<ProjectSelectionItem> Load(string solutionPath) => _reader.Read(solutionPath).Select(entry => new ProjectSelectionItem {
        ProjectName = entry.ProjectName,
        ProjectPath = entry.ProjectPath,
        RelativeProjectPath = entry.RelativeProjectPath,
        Exists = entry.Exists,
        Selected = entry.Exists
    }).ToArray();
}
