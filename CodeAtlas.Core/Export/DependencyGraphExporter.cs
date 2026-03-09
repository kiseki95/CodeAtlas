using CodeAtlas.Core.Models;
using System.Text;

namespace CodeAtlas.Core.Export;

internal static class DependencyGraphExporter {
    public static string BuildSolutionProjectGraph(SolutionAnalysisResult result) {
        var sb = new StringBuilder();

        sb.AppendLine("```mermaid");
        sb.AppendLine("graph TD");

        var lines = new HashSet<string>(StringComparer.Ordinal);

        foreach (var project in result.Projects.OrderBy(x => x.ProjectName)) {
            var projectNode = BuildNode(project.ProjectName);

            if (project.ProjectReferences.Count == 0) {
                lines.Add($"    {projectNode.Id}[\"{projectNode.Label}\"]");
                continue;
            }

            foreach (var reference in project.ProjectReferences.OrderBy(x => x)) {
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

            var targets = pair.Value
                .Where(ShouldIncludeNamespace)
                .OrderBy(x => x)
                .ToList();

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

    public static string BuildFilteredClassGraph(ProjectAnalysisResult project, int maxEdges = 60) {
        var sb = new StringBuilder();

        sb.AppendLine("```mermaid");
        sb.AppendLine("graph TD");

        var edges = new List<(string Source, string Target)>();

        foreach (var pair in project.ClassDependencyMap.OrderBy(x => x.Key)) {
            if (!ShouldIncludeClassNode(pair.Key, project)) {
                continue;
            }

            foreach (var target in pair.Value.OrderBy(x => x)) {
                if (!ShouldIncludeClassNode(target, project)) {
                    continue;
                }

                edges.Add((pair.Key, target));
            }
        }

        foreach (var edge in edges
            .Distinct()
            .OrderBy(x => x.Source, StringComparer.Ordinal)
            .ThenBy(x => x.Target, StringComparer.Ordinal)
            .Take(maxEdges)) {
            var source = BuildNode(edge.Source);
            var target = BuildNode(edge.Target);
            sb.AppendLine($"    {source.Id}[\"{source.Label}\"] --> {target.Id}[\"{target.Label}\"]");
        }

        if (edges.Count == 0) {
            var node = BuildNode(project.ProjectName);
            sb.AppendLine($"    {node.Id}[\"{node.Label}\"]");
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

    private static bool ShouldIncludeClassNode(string typeName, ProjectAnalysisResult project) {
        if (string.IsNullOrWhiteSpace(typeName)) {
            return false;
        }

        if (typeName.StartsWith("System.", StringComparison.Ordinal)) {
            return false;
        }

        if (typeName.StartsWith("Microsoft.", StringComparison.Ordinal)) {
            return false;
        }

        if (typeName.Contains("Task<", StringComparison.Ordinal) ||
            typeName.Contains("ValueTask<", StringComparison.Ordinal) ||
            typeName.Contains("List<", StringComparison.Ordinal) ||
            typeName.Contains("HashSet<", StringComparison.Ordinal) ||
            typeName.Contains("Dictionary<", StringComparison.Ordinal) ||
            typeName.Contains("IEnumerable<", StringComparison.Ordinal) ||
            typeName.Contains("IReadOnlyList<", StringComparison.Ordinal) ||
            typeName.Contains("IReadOnlyCollection<", StringComparison.Ordinal)) {
            return false;
        }

        var projectNamespaces = project.NamespaceMap.Keys;
        if (projectNamespaces.Count == 0) {
            return true;
        }

        var typeNamespace = TryGetNamespaceFromTypeName(typeName);
        if (string.IsNullOrWhiteSpace(typeNamespace)) {
            return true;
        }

        return projectNamespaces.Contains(typeNamespace);
    }

    private static string? TryGetNamespaceFromTypeName(string typeName) {
        if (string.IsNullOrWhiteSpace(typeName)) {
            return null;
        }

        var normalized = typeName;
        var genericIndex = normalized.IndexOf('<');
        if (genericIndex >= 0) {
            normalized = normalized[..genericIndex];
        }

        var lastDot = normalized.LastIndexOf('.');
        if (lastDot <= 0) {
            return null;
        }

        return normalized[..lastDot];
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

    private static string Escape(string value)
        => value.Replace("\"", "\\\"");
}