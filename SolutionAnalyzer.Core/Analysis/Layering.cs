using SolutionAnalyzer.Models;

namespace SolutionAnalyzer.Analysis;

internal static class Layering {
    public static string? DetectLayer(string projectName, IReadOnlyList<LayerRule> rules) {
        foreach (var rule in rules) {
            if (projectName.Contains(rule.LayerName, StringComparison.OrdinalIgnoreCase)) {
                return rule.LayerName;
            }
        }

        return null;
    }

    public static IEnumerable<DependencyViolation> ValidateProjectDependencies(
        IReadOnlyList<ProjectAnalysisResult> projects,
        IReadOnlyList<LayerRule> rules) {
        var result = new List<DependencyViolation>();
        var projectMap = projects.ToDictionary(p => p.ProjectName, StringComparer.OrdinalIgnoreCase);

        foreach (var project in projects) {
            if (project.LayerName is null) {
                continue;
            }

            var rule = rules.FirstOrDefault(r =>
                string.Equals(r.LayerName, project.LayerName, StringComparison.OrdinalIgnoreCase));

            if (rule?.AllowedDependencies is null) {
                continue;
            }

            foreach (var depName in project.ProjectReferences) {
                if (!projectMap.TryGetValue(depName, out var depProject)) {
                    continue;
                }

                if (depProject.LayerName is null) {
                    continue;
                }

                var allowed = rule.AllowedDependencies.Any(x =>
                    string.Equals(x, depProject.LayerName, StringComparison.OrdinalIgnoreCase));

                if (!allowed) {
                    result.Add(new DependencyViolation(
                        project.ProjectName,
                        project.LayerName,
                        depProject.ProjectName,
                        depProject.LayerName));
                }
            }
        }

        return result;
    }
}