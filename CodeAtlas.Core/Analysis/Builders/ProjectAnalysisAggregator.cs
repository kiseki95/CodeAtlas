using CodeAtlas.Core.Analysis.Evaluators;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Builders;

internal sealed class ProjectAnalysisAggregator {
    public void AddCodeFile(ProjectAnalysisResult projectResult, CodeFileAnalysisResult fileResult) {
        projectResult.CodeFiles.Add(fileResult);

        foreach (var ns in fileResult.Namespaces) {
            AddToMultiMap(projectResult.NamespaceMap, ns, fileResult.FileName);
        }

        foreach (var u in fileResult.UsingDirectives) {
            projectResult.UsingCounts.TryGetValue(u, out var count);
            projectResult.UsingCounts[u] = count + 1;
        }

        foreach (var impl in fileResult.InterfaceImplementations) {
            AddToMultiMap(projectResult.InterfaceMap, impl.InterfaceName, impl.ImplementationName);
        }

        foreach (var inh in fileResult.Inheritances) {
            AddToMultiMap(projectResult.InheritanceMap, inh.BaseTypeName, inh.DerivedTypeName);
        }

        foreach (var di in fileResult.DiRegistrations) {
            projectResult.DiRegistrations.Add(di);
        }

        foreach (var wrapper in fileResult.DiWrapperCandidates) {
            projectResult.DiWrapperCandidates.Add(wrapper);
        }

        foreach (var dep in fileResult.ClassDependencies) {
            AddToMultiMap(projectResult.ClassDependencyMap, dep.ClassName, dep.DependencyTypeName);
        }

        foreach (var nsDep in NamespaceDependencyEvaluator.Evaluate(fileResult)) {
            AddToMultiMap(projectResult.NamespaceDependencyMap, nsDep.SourceNamespace, nsDep.TargetNamespace);
        }
    }

    public void AddNonCodeFile(ProjectAnalysisResult projectResult, NonCodeFileAnalysisResult fileResult) {
        projectResult.NonCodeFiles.Add(fileResult);
    }

    private static void AddToMultiMap(Dictionary<string, HashSet<string>> map, string key, string value) {
        if (!map.TryGetValue(key, out var set)) {
            set = new HashSet<string>(StringComparer.Ordinal);
            map[key] = set;
        }

        set.Add(value);
    }
}