using System.Text;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal static class MarkdownExporter {
    private const string ReviewOptimizationHeading = "## レビュー最適化";
    private const int OutputFormatVersion = 2;

    public static IReadOnlyList<string> Export(SolutionAnalysisResult result, string outputRootDirectory, AnalyzerOptions options, ReviewExportContext reviewContext) => ExportAsync(result, outputRootDirectory, options, reviewContext).GetAwaiter().GetResult();

    public static async Task<IReadOnlyList<string>> ExportAsync(SolutionAnalysisResult result, string outputRootDirectory, AnalyzerOptions options, ReviewExportContext reviewContext, CancellationToken cancellationToken = default) {
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputRootDirectory);
        using var staging = GeneratedOutputStaging.Create(markdownDirectory);
        var stagingDirectory = staging.DirectoryPath;

        var exportedPaths = new List<string> { ExportSolutionOverview(result, stagingDirectory, options) };

        if (!options.IsReviewOptimized && DependencyGraphExporter.HasSolutionProjectGraphData(result)) {
            exportedPaths.Add(ExportSolutionGraph(result, stagingDirectory));
        }

        var projects = result.Projects.OrderBy(project => project.ProjectName, StringComparer.Ordinal).ToArray();
        var projectPaths = new string[projects.Length];
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(2, Math.Max(1, options.MaxDegreeOfParallelism)), CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, projects.Length), parallelOptions, async (index, token) => {
            var project = projects[index];
            var fileName = $"{index + 1:D2}_{SanitizeFileName(project.ProjectName)}.md";
            var path = Path.Combine(stagingDirectory, fileName);
            projectPaths[index] = await GeneratedTextFileWriter.WriteAsync(path, writer => ProjectMarkdownBuilder.Write(writer, project, options, reviewContext, token), token);
        });

        exportedPaths.AddRange(projectPaths);

        return staging.Publish(exportedPaths);
    }

    public static bool HasOutput(string outputRootDirectory) {
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputRootDirectory);
        return Directory.Exists(markdownDirectory) && Directory.EnumerateFiles(markdownDirectory, "*.md", SearchOption.TopDirectoryOnly).Any();
    }

    public static bool IsOutputConfigurationCurrent(string outputRootDirectory, AnalyzerOptions options) {
        var overviewPath = Path.Combine(OutputLayout.GetMarkdownDirectory(outputRootDirectory), "00_solution-overview.md");
        if (!File.Exists(overviewPath)) {
            return false;
        }

        try {
            var expectedMarker = BuildOutputProfileMarker(options);
            return File.ReadLines(overviewPath).Any(line => string.Equals(line.Trim(), expectedMarker, StringComparison.Ordinal));
        } catch (IOException) {
            return false;
        } catch (UnauthorizedAccessException) {
            return false;
        }
    }

    public static void DeleteRedundantStandaloneGraphFiles(string outputRootDirectory) {
        GeneratedFileCleaner.DeleteTopLevelFiles(OutputLayout.GetMarkdownDirectory(outputRootDirectory), "*.namespace.graph.md", "*.class.graph.md");
    }

    private static string ExportSolutionOverview(SolutionAnalysisResult result, string markdownDirectory, AnalyzerOptions options) {
        var builder = new StringBuilder();

        builder.AppendLine("# ソリューション概要");
        builder.AppendLine();
        builder.AppendLine(BuildOutputProfileMarker(options));
        builder.AppendLine();
        builder.AppendLine($"- ソリューション名: {result.SolutionName}");
        builder.AppendLine($"- プロジェクト数: {result.Projects.Count}");
        builder.AppendLine($"- 生成日時: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        var projects = result.Projects.OrderBy(project => project.ProjectName, StringComparer.Ordinal).ToArray();
        if (projects.Length > 0) {
            builder.AppendLine();
            builder.AppendLine("## プロジェクト一覧");
            builder.AppendLine();
            foreach (var project in projects) {
                var layer = project.LayerName is null ? "" : $" [{project.LayerName}]";
                builder.AppendLine($"- **{project.ProjectName}**{layer} : " + MarkdownFormatting.NormalizePath(project.RelativeProjectPath));
            }
        }

        var projectsWithReferences = projects.Where(project => project.ProjectReferences.Count > 0).ToArray();
        if (projectsWithReferences.Length > 0) {
            builder.AppendLine();
            builder.AppendLine("## プロジェクト依存");
            builder.AppendLine();
            foreach (var project in projectsWithReferences) {
                builder.AppendLine($"- **{project.ProjectName}** -> {string.Join(", ", project.ProjectReferences.OrderBy(reference => reference, StringComparer.Ordinal))}");
            }
        }

        if (result.DependencyViolations.Count > 0) {
            builder.AppendLine();
            builder.AppendLine("## 依存方向違反");
            builder.AppendLine();
            foreach (var violation in result.DependencyViolations.OrderBy(item => item.FromProject).ThenBy(item => item.ToProject)) {
                builder.AppendLine($"- **{violation.FromProject} [{violation.FromLayer}]** " + $"-> **{violation.ToProject} [{violation.ToLayer}]**");
            }
        }

        if (options.IsReviewOptimized) {
            AppendReviewOptimizationGuide(builder, options);
        }

        return GeneratedTextFileWriter.Write(Path.Combine(markdownDirectory, "00_solution-overview.md"), builder.ToString());
    }

    private static void AppendReviewOptimizationGuide(StringBuilder builder, AnalyzerOptions options) {
        builder.AppendLine();
        builder.AppendLine(ReviewOptimizationHeading);
        builder.AppendLine();
        builder.AppendLine($"- RiskScore {options.ReviewFullSourceRiskThreshold} 以上、DI構成、変更ファイルは全文を維持します。");
        builder.AppendLine("- 低リスクのC#ファイルは型とメンバーのシグネチャだけを出力します。");
        builder.AppendLine("- 差分レビューに変更本文がある場合、プロジェクトMarkdownでは参照だけを出力します。");

        if (!string.IsNullOrWhiteSpace(options.AdditionalReviewRequirements)) {
            builder.AppendLine();
            builder.AppendLine("## AIレビュー追加要件");
            builder.AppendLine();
            builder.AppendLine(options.AdditionalReviewRequirements.Trim());
        }
    }

    private static string ExportSolutionGraph(SolutionAnalysisResult result, string markdownDirectory) {
        var builder = new StringBuilder();
        builder.AppendLine("# ソリューション依存グラフ");
        builder.AppendLine();
        builder.AppendLine(DependencyGraphExporter.BuildSolutionProjectGraph(result));
        builder.AppendLine();

        return GeneratedTextFileWriter.Write(Path.Combine(markdownDirectory, "00_solution-dependency-graph.md"), builder.ToString());
    }

    private static string BuildOutputProfileMarker(AnalyzerOptions options) {
        var selectedProjects = string.Join("|", options.SelectedProjectPaths.Order(StringComparer.OrdinalIgnoreCase));
        var profile = string.Join("\n", OutputFormatVersion, options.OutputDetailMode, options.ReviewFullSourceRiskThreshold, options.MaxCharsPerChunk, options.MaskSecrets, options.UseGitIgnore,
            options.IncludeFormDesignerFiles, options.ProjectExportScope, options.IncludeReferencedProjects, selectedProjects, options.AdditionalReviewRequirements?.Trim() ?? "");
        return $"<!-- CodeAtlas-Output-Profile: {SnapshotHashService.ComputeSha256(profile)} -->";
    }

    private static string SanitizeFileName(string name) {
        foreach (var character in Path.GetInvalidFileNameChars()) {
            name = name.Replace(character, '_');
        }

        return name.Replace(' ', '_');
    }
}
