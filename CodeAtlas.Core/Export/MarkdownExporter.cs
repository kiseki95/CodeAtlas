using System.Text;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Export;

internal static class MarkdownExporter {
    public static IReadOnlyList<string> Export(SolutionAnalysisResult result, string outputRootDirectory, AnalyzerOptions options) {
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputRootDirectory);
        Directory.CreateDirectory(markdownDirectory);
        GeneratedFileCleaner.DeleteTopLevelFiles(markdownDirectory, "*.md");

        var exportedPaths = new List<string> {
            ExportSolutionOverview(result, markdownDirectory),
            ExportSolutionGraph(result, markdownDirectory)
        };

        var index = 1;
        foreach (var project in result.Projects.OrderBy(project => project.ProjectName)) {
            var fileName = $"{index:D2}_{SanitizeFileName(project.ProjectName)}.md";
            var path = Path.Combine(markdownDirectory, fileName);
            GeneratedTextFileWriter.Write(path, ProjectMarkdownBuilder.Build(project, options));
            exportedPaths.Add(path);
            index++;
        }

        return exportedPaths;
    }

    public static bool HasOutput(string outputRootDirectory) {
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputRootDirectory);
        return Directory.Exists(markdownDirectory) && Directory.EnumerateFiles(markdownDirectory, "*.md", SearchOption.TopDirectoryOnly).Any();
    }

    public static void DeleteRedundantStandaloneGraphFiles(string outputRootDirectory) {
        GeneratedFileCleaner.DeleteTopLevelFiles(OutputLayout.GetMarkdownDirectory(outputRootDirectory), "*.namespace.graph.md", "*.class.graph.md");
    }

    private static string ExportSolutionOverview(SolutionAnalysisResult result, string markdownDirectory) {
        var builder = new StringBuilder();

        builder.AppendLine("# ソリューション概要");
        builder.AppendLine();
        builder.AppendLine($"- ソリューション名: {result.SolutionName}");
        builder.AppendLine($"- プロジェクト数: {result.Projects.Count}");
        builder.AppendLine($"- 生成日時: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine();
        builder.AppendLine("## プロジェクト一覧");
        builder.AppendLine();

        foreach (var project in result.Projects.OrderBy(project => project.ProjectName)) {
            var layer = project.LayerName is null ? "" : $" [{project.LayerName}]";
            builder.AppendLine($"- **{project.ProjectName}**{layer} : " + MarkdownFormatting.NormalizePath(project.RelativeProjectPath));
        }

        builder.AppendLine();
        builder.AppendLine("## プロジェクト依存");
        builder.AppendLine();

        foreach (var project in result.Projects.OrderBy(project => project.ProjectName)) {
            var references = project.ProjectReferences.Count == 0 ? "_(なし)_" : string.Join(", ", project.ProjectReferences.OrderBy(reference => reference));
            builder.AppendLine($"- **{project.ProjectName}** -> {references}");
        }

        builder.AppendLine();
        builder.AppendLine("## 依存方向違反");
        builder.AppendLine();

        if (result.DependencyViolations.Count == 0) {
            builder.AppendLine("- _(なし)_");
        } else {
            foreach (var violation in result.DependencyViolations.OrderBy(item => item.FromProject).ThenBy(item => item.ToProject)) {
                builder.AppendLine($"- **{violation.FromProject} [{violation.FromLayer}]** " + $"-> **{violation.ToProject} [{violation.ToLayer}]**");
            }
        }

        return GeneratedTextFileWriter.Write(Path.Combine(markdownDirectory, "00_solution-overview.md"), builder.ToString());
    }

    private static string ExportSolutionGraph(SolutionAnalysisResult result, string markdownDirectory) {
        var builder = new StringBuilder();
        builder.AppendLine("# ソリューション依存グラフ");
        builder.AppendLine();
        builder.AppendLine(DependencyGraphExporter.BuildSolutionProjectGraph(result));
        builder.AppendLine();

        return GeneratedTextFileWriter.Write(Path.Combine(markdownDirectory, "00_solution-dependency-graph.md"), builder.ToString());
    }

    private static string SanitizeFileName(string name) {
        foreach (var character in Path.GetInvalidFileNameChars()) {
            name = name.Replace(character, '_');
        }

        return name.Replace(' ', '_');
    }
}
