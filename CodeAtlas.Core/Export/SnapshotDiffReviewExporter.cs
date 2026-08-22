using System.Text;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Export;

internal static class SnapshotDiffReviewExporter {
    public static IReadOnlyList<string> Export(SolutionAnalysisResult result, SnapshotDiffResult diff, string outputRootDirectory, AnalyzerOptions options) => ExportAsync(result, diff, outputRootDirectory, options).GetAwaiter().GetResult();

    public static async Task<IReadOnlyList<string>> ExportAsync(SolutionAnalysisResult result, SnapshotDiffResult diff, string outputRootDirectory, AnalyzerOptions options, CancellationToken cancellationToken = default) {
        var directory = OutputLayout.GetDiffReviewDirectory(outputRootDirectory);
        using var staging = GeneratedOutputStaging.Create(directory);
        var stagingDirectory = staging.DirectoryPath;

        var exporters = new Func<CancellationToken, Task<string>>[] {
            _ => Task.FromResult(ExportOverview(result, diff, stagingDirectory)),
            _ => Task.FromResult(ExportChangedFiles(diff, stagingDirectory)),
            token => ExportChangedContentAsync(result, diff, stagingDirectory, options, token),
            _ => Task.FromResult(ExportReviewPrompt(diff, stagingDirectory))
        };
        var paths = new string[exporters.Length];
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(2, Math.Max(1, options.MaxDegreeOfParallelism)), CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, exporters.Length), parallelOptions, async (index, token) => {
            token.ThrowIfCancellationRequested();
            paths[index] = await exporters[index](token);
        });

        return staging.Publish(paths);
    }

    private static string ExportOverview(SolutionAnalysisResult result, SnapshotDiffResult diff, string directory) {
        var changedFiles = diff.ChangedFiles.ToArray();
        var changedProjects = changedFiles.Select(file => file.ProjectName).Where(project => !string.IsNullOrWhiteSpace(project)).Select(project => project!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(project => project, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var builder = new StringBuilder();

        builder.AppendLine("# Snapshot Diff Overview");
        builder.AppendLine();
        builder.AppendLine($"- Solution: {result.SolutionName}");
        builder.AppendLine($"- Baseline generated at: " + FormatDate(diff.BaselineSnapshot?.GeneratedAt));
        builder.AppendLine($"- Current generated at: " + $"{diff.CurrentSnapshot.GeneratedAt:yyyy-MM-dd HH:mm:ss zzz}");
        AppendChangeCounts(builder, changedFiles);
        builder.AppendLine();
        builder.AppendLine("## Snapshot Compatibility");
        builder.AppendLine();

        if (diff.BaselineSnapshot is null) {
            builder.AppendLine("- Baseline snapshot: _(none)_");
        } else {
            builder.AppendLine($"- Previous project scope: " + diff.BaselineSnapshot.ProjectExportScope);
            builder.AppendLine($"- Current project scope: " + diff.CurrentSnapshot.ProjectExportScope);
            builder.AppendLine($"- Previous include referenced projects: " + diff.BaselineSnapshot.IncludeReferencedProjects);
            builder.AppendLine($"- Current include referenced projects: " + diff.CurrentSnapshot.IncludeReferencedProjects);
            builder.AppendLine($"- Previous project count: " + diff.BaselineSnapshot.Projects.Count);
            builder.AppendLine($"- Current project count: " + diff.CurrentSnapshot.Projects.Count);
        }

        if (changedProjects.Length > 0) {
            builder.AppendLine();
            builder.AppendLine("## Changed Projects");
            builder.AppendLine();
            foreach (var project in changedProjects) {
                builder.AppendLine($"- {project}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Note");
        builder.AppendLine();
        builder.AppendLine("This package is based on the previous CodeAtlas snapshot, not Git history.");

        return Write(directory, "00_snapshot-diff-overview.md", builder);
    }

    private static string ExportChangedFiles(SnapshotDiffResult diff, string directory) {
        var builder = new StringBuilder();
        builder.AppendLine("# Changed Files");
        builder.AppendLine();

        AppendChangedFileSection(builder, "Added", diff, SnapshotChangeKind.Added);
        AppendChangedFileSection(builder, "Modified", diff, SnapshotChangeKind.Modified);
        AppendChangedFileSection(builder, "Deleted", diff, SnapshotChangeKind.Deleted);

        return Write(directory, "01_changed-files.md", builder);
    }

    private static Task<string> ExportChangedContentAsync(SolutionAnalysisResult result, SnapshotDiffResult diff, string directory, AnalyzerOptions options, CancellationToken cancellationToken) => GeneratedTextFileWriter.WriteAsync(Path.Combine(directory, "02_changed-content.md"), writer => SnapshotChangedContentBuilder.Write(writer, result, diff, options, cancellationToken), cancellationToken);

    private static string ExportReviewPrompt(SnapshotDiffResult diff, string directory) {
        var changedFiles = diff.ChangedFiles.ToArray();
        var builder = new StringBuilder();

        builder.AppendLine("# Diff Review Prompt");
        builder.AppendLine();
        builder.AppendLine("You are reviewing only the files changed since the previous CodeAtlas snapshot.");
        builder.AppendLine();
        builder.AppendLine("Important:");
        builder.AppendLine("- Do not assume unchanged files were provided in full.");
        builder.AppendLine("- Focus on whether the changes are consistent with the existing architecture.");
        builder.AppendLine("- Use the project and namespace context as architectural hints.");
        builder.AppendLine("- If context is insufficient, explicitly say what additional file or project is needed.");
        builder.AppendLine("- Prioritize concrete risks, regressions, responsibility drift, dependency direction issues, and maintainability problems.");
        builder.AppendLine();
        builder.AppendLine("## Change Summary");
        builder.AppendLine();
        AppendChangeCounts(builder, changedFiles);

        return Write(directory, "03_diff-review-prompt.md", builder);
    }

    private static void AppendChangedFileSection(StringBuilder builder, string title, SnapshotDiffResult diff, SnapshotChangeKind kind) {
        var files = diff.ChangedFiles.Where(file => file.ChangeKind == kind)
            .OrderBy(file => file.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length == 0) {
            return;
        }

        builder.AppendLine($"## {title}");
        builder.AppendLine();
        foreach (var file in files) {
            var project = string.IsNullOrWhiteSpace(file.ProjectName) ? "" : $" ({file.ProjectName})";
            builder.AppendLine($"- {MarkdownFormatting.NormalizePath(file.RelativePath)}" + project);
        }

        builder.AppendLine();
    }

    private static void AppendChangeCounts(StringBuilder builder, IReadOnlyCollection<SnapshotDiffFile> files) {
        builder.AppendLine($"- Changed files: {files.Count}");
        builder.AppendLine($"- Added: {files.Count(file => file.ChangeKind == SnapshotChangeKind.Added)}");
        builder.AppendLine($"- Modified: {files.Count(file => file.ChangeKind == SnapshotChangeKind.Modified)}");
        builder.AppendLine($"- Deleted: {files.Count(file => file.ChangeKind == SnapshotChangeKind.Deleted)}");
    }

    private static string Write(string directory, string fileName, StringBuilder builder) {
        return GeneratedTextFileWriter.Write(directory, fileName, builder);
    }

    private static string FormatDate(DateTimeOffset? value) => value.HasValue ? value.Value.ToString("yyyy-MM-dd HH:mm:ss zzz") : "(none)";
}
