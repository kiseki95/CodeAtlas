using Microsoft.CodeAnalysis;

namespace CodeAtlas.Core.Analysis.Orchestration;

internal static class ProjectSelectionService {
    public static IReadOnlyList<Project> SelectProjects(Solution solution, AnalyzerOptions options) {
        var analyzableProjects = solution.Projects.Where(IsAnalyzableProject).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();

        var selected = options.ProjectExportScope switch {
            Models.ProjectExportScope.AllProjectsInSolution =>
                analyzableProjects,

            Models.ProjectExportScope.SelectedProjects =>
                SelectExplicitProjects(analyzableProjects, options),

            Models.ProjectExportScope.LoadedProjectsOnly =>
                analyzableProjects,

            _ => throw new InvalidOperationException(
                $"未対応のプロジェクト出力範囲です: {options.ProjectExportScope}")
        };

        if (options.IncludeReferencedProjects) {
            selected = IncludeReferencedProjects(selected, analyzableProjects);
        }

        return selected.OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
    }

    private static bool IsAnalyzableProject(Project project) {
        if (string.IsNullOrWhiteSpace(project.FilePath)) {
            return false;
        }

        return File.Exists(project.FilePath);
    }

    private static List<Project> SelectExplicitProjects(IReadOnlyList<Project> projects, AnalyzerOptions options) {
        if (options.SelectedProjectPaths.Count == 0) {
            return [];
        }

        return projects
            .Where(project => {
                if (string.IsNullOrWhiteSpace(project.FilePath)) {
                    return false;
                }

                var fullPath = Path.GetFullPath(project.FilePath);
                return options.SelectedProjectPaths.Contains(fullPath);
            })
            .ToList();
    }

    private static List<Project> IncludeReferencedProjects(IReadOnlyList<Project> selectedProjects, IReadOnlyList<Project> allProjects) {
        var byId = allProjects.ToDictionary(p => p.Id);
        var result = new Dictionary<ProjectId, Project>();

        var pending = new Stack<Project>(selectedProjects);

        while (pending.Count > 0) {
            var project = pending.Pop();

            if (result.ContainsKey(project.Id)) {
                continue;
            }

            result[project.Id] = project;

            foreach (var reference in project.ProjectReferences) {
                if (byId.TryGetValue(reference.ProjectId, out var referencedProject)) {
                    pending.Push(referencedProject);
                }
            }
        }

        return result.Values.ToList();
    }
}