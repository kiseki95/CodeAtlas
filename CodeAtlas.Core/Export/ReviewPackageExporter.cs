using CodeAtlas.Core.Analysis.Evaluators;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using System.Text;

namespace CodeAtlas.Core.Export;

internal static class ReviewPackageExporter {
    public static IReadOnlyList<string> Export(SolutionAnalysisResult result, string outputRootDirectory, AnalyzerOptions options) {
        var reviewPackagesDirectory = OutputLayout.GetReviewPackagesDirectory(outputRootDirectory);
        Directory.CreateDirectory(reviewPackagesDirectory);

        return new[]
        {
            ExportArchitectureReview(result, reviewPackagesDirectory, options),
            ExportHighRiskChunks(result, reviewPackagesDirectory, options),
            ExportTopFilesReview(result, reviewPackagesDirectory, options)
        };
    }

    private static string ExportArchitectureReview(SolutionAnalysisResult result, string reviewPackagesDirectory, AnalyzerOptions options) {
        var sb = new StringBuilder();

        sb.AppendLine("# Architecture Review Package");
        sb.AppendLine();
        AppendCommonPromptHeader(
            sb,
            "You are a senior software architect.",
            [
                "Review dependency direction and layering consistency.",
                "Check whether responsibilities are separated appropriately.",
                "Focus on namespace structure, project dependencies, and architectural hotspots."
            ]);

        if (!string.IsNullOrWhiteSpace(options.AdditionalReviewRequirements)) {
            sb.AppendLine("## Additional Review Requirements");
            sb.AppendLine();
            sb.AppendLine(options.AdditionalReviewRequirements.Trim());
            sb.AppendLine();
        }

        sb.AppendLine("## Solution Overview");
        sb.AppendLine();
        sb.AppendLine($"- Solution: {result.SolutionName}");
        sb.AppendLine($"- Project count: {result.Projects.Count}");
        sb.AppendLine();

        sb.AppendLine("## Project Dependencies");
        sb.AppendLine();
        foreach (var project in result.Projects.OrderBy(x => x.ProjectName)) {
            var refs = project.ProjectReferences.Count == 0
                ? "_(none)_"
                : string.Join(", ", project.ProjectReferences.OrderBy(x => x));
            sb.AppendLine($"- **{project.ProjectName}** -> {refs}");
        }

        sb.AppendLine();
        sb.AppendLine("## Dependency Violations");
        sb.AppendLine();
        if (result.DependencyViolations.Count == 0) {
            sb.AppendLine("- _(none)_");
        } else {
            foreach (var v in result.DependencyViolations
                         .OrderBy(x => x.FromProject)
                         .ThenBy(x => x.ToProject)) {
                sb.AppendLine($"- **{v.FromProject} [{v.FromLayer}]** -> **{v.ToProject} [{v.ToLayer}]**");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Project Namespace Graphs");
        sb.AppendLine();
        foreach (var project in result.Projects
                     .OrderByDescending(GetProjectRiskScore)
                     .ThenBy(x => x.ProjectName)) {
            sb.AppendLine($"### {project.ProjectName}");
            sb.AppendLine();
            sb.AppendLine($"- ProjectRiskScore: **{GetProjectRiskScore(project)}**");
            sb.AppendLine();
            sb.AppendLine(DependencyGraphExporter.BuildProjectNamespaceGraph(project));
            sb.AppendLine();
        }

        var path = Path.Combine(reviewPackagesDirectory, "10_ArchitectureReview.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        return path;
    }

    private static string ExportHighRiskChunks(SolutionAnalysisResult result, string reviewPackagesDirectory, AnalyzerOptions options) {
        var sb = new StringBuilder();

        sb.AppendLine("# High Risk Chunks Review Package");
        sb.AppendLine();
        AppendCommonPromptHeader(
            sb,
            "You are a senior code reviewer.",
            [
                "Review the following high-risk code chunks first.",
                "Focus on potential bugs, architectural problems, security concerns, and maintainability issues.",
                "Prioritize findings by severity and explain why each issue matters."
            ]);

        if (!string.IsNullOrWhiteSpace(options.AdditionalReviewRequirements)) {
            sb.AppendLine("## Additional Review Requirements");
            sb.AppendLine();
            sb.AppendLine(options.AdditionalReviewRequirements.Trim());
            sb.AppendLine();
        }

        var topFiles = result.Projects
            .SelectMany(p => p.CodeFiles.Select(f => new { Project = p, File = f }))
            .OrderByDescending(x => x.File.RiskScore)
            .ThenBy(x => x.File.RelativeFilePath, StringComparer.Ordinal)
            .Take(8)
            .ToList();

        sb.AppendLine("## Selected Files");
        sb.AppendLine();
        if (topFiles.Count == 0) {
            sb.AppendLine("- _(none)_");
        } else {
            foreach (var item in topFiles) {
                sb.AppendLine($"- **Score {item.File.RiskScore}** : {Normalize(item.File.RelativeFilePath)}");
                if (item.File.RiskReasons.Count > 0) {
                    sb.AppendLine($"  - {string.Join(" / ", item.File.RiskReasons)}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        foreach (var item in topFiles) {
            var chunks = item.File.CodeChunks.Count > 0
                ? item.File.CodeChunks.OrderByDescending(x => ChunkRiskEvaluator.Evaluate(x, item.File))
                    .ThenBy(x => x.Index).Take(3).ToList()
                : new List<CodeFileChunk>
                {
                    new CodeFileChunk
                    {
                        Index = 1,
                        Kind = "File",
                        Hint = "Whole file",
                        Content = item.File.SourceCode
                    }
                };

            foreach (var chunk in chunks) {
                var masked = ContentMasker.Mask(chunk.Content, options);

                sb.AppendLine($"## File: {Normalize(item.File.RelativeFilePath)} / Chunk {chunk.Index}");
                sb.AppendLine();
                sb.AppendLine($"- Project: {item.Project.ProjectName}");
                sb.AppendLine($"- FileRiskScore: **{item.File.RiskScore}**");
                sb.AppendLine($"- ChunkKind: {chunk.Kind}");
                sb.AppendLine($"- ChunkHint: {chunk.Hint}");
                sb.AppendLine($"- ChunkScore: **{ChunkRiskEvaluator.Evaluate(chunk, item.File)}**");
                if (item.File.RiskReasons.Count > 0) {
                    sb.AppendLine($"- RiskReasons: {string.Join(" / ", item.File.RiskReasons)}");
                }

                sb.AppendLine();
                sb.AppendLine("```csharp");
                sb.AppendLine(masked.TrimEnd());
                sb.AppendLine("```");
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }
        }

        var path = Path.Combine(reviewPackagesDirectory, "11_HighRiskChunks.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        return path;
    }

    private static string ExportTopFilesReview(SolutionAnalysisResult result, string reviewPackagesDirectory, AnalyzerOptions options) {
        var sb = new StringBuilder();

        sb.AppendLine("# Top Files Review Package");
        sb.AppendLine();
        AppendCommonPromptHeader(
            sb,
            "You are a senior code reviewer.",
            [
                "Review the following files first.",
                "Focus on architectural problems, complex logic, maintainability issues, and refactoring opportunities.",
                "For each file, explain concrete risks and recommended improvements."
            ]);

        if (!string.IsNullOrWhiteSpace(options.AdditionalReviewRequirements)) {
            sb.AppendLine("## Additional Review Requirements");
            sb.AppendLine();
            sb.AppendLine(options.AdditionalReviewRequirements.Trim());
            sb.AppendLine();
        }

        var topFiles = result.Projects
            .SelectMany(p => p.CodeFiles.Select(f => new { Project = p, File = f }))
            .OrderByDescending(x => x.File.RiskScore)
            .ThenBy(x => x.File.RelativeFilePath, StringComparer.Ordinal).Take(12).ToList();

        sb.AppendLine("## Selected Files");
        sb.AppendLine();
        if (topFiles.Count == 0) {
            sb.AppendLine("- _(none)_");
        } else {
            foreach (var item in topFiles) {
                sb.AppendLine($"- **Score {item.File.RiskScore}** : {Normalize(item.File.RelativeFilePath)}");
                if (item.File.RiskReasons.Count > 0) {
                    sb.AppendLine($"  - {string.Join(" / ", item.File.RiskReasons)}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        foreach (var item in topFiles) {
            var masked = ContentMasker.Mask(item.File.SourceCode, options);

            sb.AppendLine($"## File: {Normalize(item.File.RelativeFilePath)}");
            sb.AppendLine();
            sb.AppendLine($"- Project: {item.Project.ProjectName}");
            sb.AppendLine($"- RiskScore: **{item.File.RiskScore}**");
            if (item.File.RiskReasons.Count > 0) {
                sb.AppendLine($"- RiskReasons: {string.Join(" / ", item.File.RiskReasons)}");
            }

            sb.AppendLine();
            sb.AppendLine("```csharp");
            sb.AppendLine(masked.TrimEnd());
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }

        var path = Path.Combine(reviewPackagesDirectory, "12_TopFilesReview.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        return path;
    }

    private static void AppendCommonPromptHeader(StringBuilder sb, string role, IEnumerable<string> instructions) {
        sb.AppendLine("## Review Task");
        sb.AppendLine();
        sb.AppendLine(role);
        sb.AppendLine();

        foreach (var instruction in instructions) {
            sb.AppendLine($"- {instruction}");
        }

        sb.AppendLine();
    }

    private static int GetProjectRiskScore(ProjectAnalysisResult project) => project.CodeFiles.Sum(x => x.RiskScore);

    private static string Normalize(string path) => path.Replace('\\', '/');
}