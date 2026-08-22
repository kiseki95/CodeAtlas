using CodeAtlas.Core.Models;
using System.Text;

namespace CodeAtlas.Core.Export;

internal static class DependencyGraphExporter {
    public static bool HasSolutionProjectGraphData(SolutionAnalysisResult result) => result.Projects.Any(project => project.ProjectReferences.Count > 0);

    public static bool HasProjectNamespaceGraphData(ProjectAnalysisResult project) => project.NamespaceDependencyMap.Keys.Any(ShouldIncludeNamespace);

    public static string BuildSolutionProjectGraph(SolutionAnalysisResult result) {
        var sb = new StringBuilder();

        sb.AppendLine("```mermaid");
        sb.AppendLine("graph TD");

        var lines = new HashSet<string>(StringComparer.Ordinal);

        foreach (var project in result.Projects.OrderBy(x => x.ProjectName, StringComparer.Ordinal)) {
            var projectNode = BuildNode(project.ProjectName);

            if (project.ProjectReferences.Count == 0) {
                lines.Add($"    {projectNode.Id}[\"{projectNode.Label}\"]");
                continue;
            }

            foreach (var reference in project.ProjectReferences.OrderBy(x => x, StringComparer.Ordinal)) {
                var refNode = BuildNode(reference);
                lines.Add($"    {projectNode.Id}[\"{projectNode.Label}\"] --> {refNode.Id}[\"{refNode.Label}\"]");
            }
        }

        foreach (var line in lines.OrderBy(x => x, StringComparer.Ordinal)) {
            sb.AppendLine(line);
        }

        sb.AppendLine("```");

        return sb.ToString();
    }

    public static string BuildProjectNamespaceGraph(ProjectAnalysisResult project) {
        var sb = new StringBuilder();

        sb.AppendLine("```mermaid");
        sb.AppendLine("graph TD");

        var lines = new HashSet<string>(StringComparer.Ordinal);

        foreach (var pair in project.NamespaceDependencyMap.OrderBy(x => x.Key)) {
            if (!ShouldIncludeNamespace(pair.Key)) {
                continue;
            }

            var source = BuildNode(pair.Key);

            var targets = pair.Value.Where(ShouldIncludeNamespace).OrderBy(x => x).ToList();

            if (targets.Count == 0) {
                lines.Add($"    {source.Id}[\"{source.Label}\"]");
                continue;
            }

            foreach (var targetNs in targets) {
                var target = BuildNode(targetNs);
                lines.Add($"    {source.Id}[\"{source.Label}\"] --> {target.Id}[\"{target.Label}\"]");
            }
        }

        if (lines.Count == 0) {
            var node = BuildNode(project.ProjectName);
            lines.Add($"    {node.Id}[\"{node.Label}\"]");
        }

        foreach (var line in lines.OrderBy(x => x, StringComparer.Ordinal)) {
            sb.AppendLine(line);
        }

        sb.AppendLine("```");

        return sb.ToString();
    }

    private static bool ShouldIncludeNamespace(string namespaceName) {
        if (string.IsNullOrWhiteSpace(namespaceName)) {
            return false;
        }

        if (namespaceName.StartsWith("System", StringComparison.Ordinal)) {
            return false;
        }

        if (namespaceName.StartsWith("Microsoft", StringComparison.Ordinal)) {
            return false;
        }

        return true;
    }

    private static (string Id, string Label) BuildNode(string raw) {
        var label = Escape(raw);
        var id = Sanitize(raw);
        return (id, label);
    }

    private static string Sanitize(string value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return "Unknown";
        }

        var sb = new StringBuilder(value.Length + 8);

        if (!char.IsLetter(value[0]) && value[0] != '_') {
            sb.Append('_');
        }

        foreach (var ch in value) {
            sb.Append(char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_');
        }

        return sb.ToString();
    }

    private static string Escape(string value) => value.Replace("\"", "\\\"");
}
