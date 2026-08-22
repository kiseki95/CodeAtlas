using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Models;
using Microsoft.CodeAnalysis;

namespace CodeAtlas.Core.Tests.Analysis.Orchestration;

public sealed class ProjectSelectionServiceTests {
    [Fact]
    public void SelectProjects_SelectedScopeCanIncludeTransitiveReferencesAndIgnoresMissingProjects() {
        var root = CreateDirectory();
        try {
            using var workspace = new AdhocWorkspace();
            var alpha = AddProject(workspace, root, "Alpha", exists: true);
            var beta = AddProject(workspace, root, "Beta", exists: true);
            var gamma = AddProject(workspace, root, "Gamma", exists: true);
            AddProject(workspace, root, "Missing", exists: false);
            var solution = workspace.CurrentSolution
                .AddProjectReference(alpha.Id, new ProjectReference(beta.Id))
                .AddProjectReference(beta.Id, new ProjectReference(gamma.Id));
            var options = new AnalyzerOptions { ProjectExportScope = ProjectExportScope.SelectedProjects, IncludeReferencedProjects = true };
            options.SelectedProjectPaths.Add(Path.GetFullPath(alpha.FilePath!));

            var selected = ProjectSelectionService.SelectProjects(solution, options);

            Assert.Equal(["Alpha", "Beta", "Gamma"], selected.Select(project => project.Name));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void SelectProjects_AllLoadedSelectedEmptyAndUnsupportedScopesBehaveDeterministically() {
        var root = CreateDirectory();
        try {
            using var workspace = new AdhocWorkspace();
            AddProject(workspace, root, "Zulu", exists: true);
            AddProject(workspace, root, "Alpha", exists: true);
            AddProject(workspace, root, "Missing", exists: false);
            var solution = workspace.CurrentSolution;

            Assert.Equal(["Alpha", "Zulu"], ProjectSelectionService.SelectProjects(solution, new AnalyzerOptions { ProjectExportScope = ProjectExportScope.AllProjectsInSolution }).Select(project => project.Name));
            Assert.Equal(["Alpha", "Zulu"], ProjectSelectionService.SelectProjects(solution, new AnalyzerOptions { ProjectExportScope = ProjectExportScope.LoadedProjectsOnly }).Select(project => project.Name));
            Assert.Empty(ProjectSelectionService.SelectProjects(solution, new AnalyzerOptions { ProjectExportScope = ProjectExportScope.SelectedProjects }));
            Assert.Throws<InvalidOperationException>(() => ProjectSelectionService.SelectProjects(solution, new AnalyzerOptions { ProjectExportScope = (ProjectExportScope)999 }));
        } finally {
            DeleteDirectory(root);
        }
    }

    private static Project AddProject(AdhocWorkspace workspace, string root, string name, bool exists) {
        var projectPath = Path.Combine(root, name, $"{name}.csproj");
        if (exists) {
            Directory.CreateDirectory(Path.GetDirectoryName(projectPath)!);
            File.WriteAllText(projectPath, "<Project />");
        }

        return workspace.AddProject(ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Create(), name, name, LanguageNames.CSharp, filePath: projectPath));
    }

    private static string CreateDirectory() {
        var path = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path) {
        if (Directory.Exists(path)) {
            Directory.Delete(path, true);
        }
    }
}
