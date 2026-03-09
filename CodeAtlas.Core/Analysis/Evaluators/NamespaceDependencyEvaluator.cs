using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Evaluators;

internal static class NamespaceDependencyEvaluator {
    public static IEnumerable<(string SourceNamespace, string TargetNamespace)> Evaluate(CodeFileAnalysisResult fileResult) {
        if (fileResult.Namespaces.Count == 0) {
            yield break;
        }

        foreach (var sourceNs in fileResult.Namespaces) {
            var targets = new HashSet<string>(StringComparer.Ordinal);

            foreach (var u in fileResult.UsingDirectives) {
                if (string.IsNullOrWhiteSpace(u)) {
                    continue;
                }

                if (string.Equals(u, sourceNs, StringComparison.Ordinal)) {
                    continue;
                }

                targets.Add(u);
            }

            foreach (var dep in fileResult.ClassDependencies) {
                var ns = TryGetNamespaceFromTypeName(dep.DependencyTypeName);
                if (string.IsNullOrWhiteSpace(ns)) {
                    continue;
                }

                if (string.Equals(ns, sourceNs, StringComparison.Ordinal)) {
                    continue;
                }

                targets.Add(ns);
            }

            foreach (var target in targets.OrderBy(x => x)) {
                yield return (sourceNs, target);
            }
        }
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
}