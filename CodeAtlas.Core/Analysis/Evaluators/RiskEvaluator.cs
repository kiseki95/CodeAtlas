using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Evaluators;

internal static class RiskEvaluator {
    private static readonly string[] RiskKeywords =
    [
        "sql",
        "connectionstring",
        "password",
        "secret",
        "token",
        "httpclient",
        "file.",
        "directory.",
        "reflection",
        "activator",
        "process.start",
        "task.run",
        "thread",
        "lock ",
        "unsafe"
    ];

    public static void Evaluate(SyntaxNode root, CodeFileAnalysisResult fileResult) {
        var score = 0;
        var reasons = fileResult.RiskReasons;

        if (fileResult.DiRegistrations.Count > 0) {
            score += 10;
            reasons.Add($"DI registration x{fileResult.DiRegistrations.Count}");
        }

        if (fileResult.DiWrapperCandidates.Count > 0) {
            score += 8;
            reasons.Add($"DI wrapper candidate x{fileResult.DiWrapperCandidates.Count}");
        }

        var dependencyCount = fileResult.ClassDependencies
            .Select(x => x.DependencyTypeName)
            .Distinct(StringComparer.Ordinal)
            .Count();

        if (dependencyCount >= 12) {
            score += 10;
            reasons.Add($"High dependency count: {dependencyCount}");
        } else if (dependencyCount >= 8) {
            score += 6;
            reasons.Add($"Medium dependency count: {dependencyCount}");
        } else if (dependencyCount >= 4) {
            score += 3;
            reasons.Add($"Dependency count: {dependencyCount}");
        }

        var namespaceCount = fileResult.UsingDirectives.Count;
        if (namespaceCount >= 12) {
            score += 6;
            reasons.Add($"High namespace usage: {namespaceCount}");
        } else if (namespaceCount >= 8) {
            score += 3;
            reasons.Add($"Namespace usage: {namespaceCount}");
        }

        var lineCount = CountLines(fileResult.SourceCode);
        if (lineCount >= 400) {
            score += 10;
            reasons.Add($"Large file: {lineCount} lines");
        } else if (lineCount >= 200) {
            score += 6;
            reasons.Add($"Medium-large file: {lineCount} lines");
        } else if (lineCount >= 100) {
            score += 3;
            reasons.Add($"File size: {lineCount} lines");
        }

        var methodCount = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Count();
        var ifCount = root.DescendantNodes().OfType<IfStatementSyntax>().Count();
        var loopCount =
            root.DescendantNodes().OfType<ForStatementSyntax>().Count() +
            root.DescendantNodes().OfType<ForEachStatementSyntax>().Count() +
            root.DescendantNodes().OfType<WhileStatementSyntax>().Count() +
            root.DescendantNodes().OfType<DoStatementSyntax>().Count();

        var branchingScore = ifCount + loopCount;

        if (branchingScore >= 20) {
            score += 10;
            reasons.Add($"High branching: if/loop={branchingScore}");
        } else if (branchingScore >= 10) {
            score += 6;
            reasons.Add($"Medium branching: if/loop={branchingScore}");
        } else if (branchingScore >= 5) {
            score += 3;
            reasons.Add($"Branching: if/loop={branchingScore}");
        }

        if (methodCount >= 15) {
            score += 5;
            reasons.Add($"Many methods: {methodCount}");
        }

        var lowered = fileResult.SourceCode.ToLowerInvariant();
        var matchedKeywords = RiskKeywords
            .Where(k => lowered.Contains(k, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (matchedKeywords.Count > 0) {
            score += Math.Min(10, matchedKeywords.Count * 2);
            reasons.Add("Risk keywords: " + string.Join(", ", matchedKeywords));
        }

        fileResult.RiskScore = score;
    }

    private static int CountLines(string text) {
        if (string.IsNullOrEmpty(text)) {
            return 0;
        }

        var count = 1;
        foreach (var ch in text) {
            if (ch == '\n') {
                count++;
            }
        }

        return count;
    }
}