using System.Text;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal static class SnapshotDiffReviewExporter {
    private const string SolutionLevelProjectName = "(solution)";

    public static IReadOnlyList<string> Export(
        SolutionAnalysisResult result,
        SnapshotDiffResult diff,
        string outputRootDirectory,
        AnalyzerOptions options) {
        var diffReviewDirectory =
            OutputLayout.GetDiffReviewDirectory(outputRootDirectory);

        Directory.CreateDirectory(diffReviewDirectory);
        DeletePreviousMarkdownFiles(diffReviewDirectory);

        return [
            ExportOverview(result, diff, diffReviewDirectory),
            ExportChangedFiles(diff, diffReviewDirectory),
            ExportChangedContent(result, diff, diffReviewDirectory, options),
            ExportReviewPrompt(diff, diffReviewDirectory)
        ];
    }

    private static string ExportOverview(
        SolutionAnalysisResult result,
        SnapshotDiffResult diff,
        string directory) {
        var changed = diff.ChangedFiles.ToList();

        var changedProjects = changed
            .Select(x => x.ProjectName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sb = new StringBuilder();

        sb.AppendLine("# Snapshot Diff Overview");
        sb.AppendLine();
        sb.AppendLine($"- Solution: {result.SolutionName}");
        sb.AppendLine(
            $"- Baseline generated at: {FormatDate(diff.BaselineSnapshot?.GeneratedAt)}");
        sb.AppendLine(
            $"- Current generated at: {diff.CurrentSnapshot.GeneratedAt:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"- Changed files: {changed.Count}");
        sb.AppendLine(
            $"- Added: {changed.Count(x => x.ChangeKind == SnapshotChangeKind.Added)}");
        sb.AppendLine(
            $"- Modified: {changed.Count(x => x.ChangeKind == SnapshotChangeKind.Modified)}");
        sb.AppendLine(
            $"- Deleted: {changed.Count(x => x.ChangeKind == SnapshotChangeKind.Deleted)}");
        sb.AppendLine();

        sb.AppendLine("## Snapshot Compatibility");
        sb.AppendLine();

        if (diff.BaselineSnapshot is null) {
            sb.AppendLine("- Baseline snapshot: _(none)_");
        } else {
            sb.AppendLine(
                $"- Previous project scope: {diff.BaselineSnapshot.ProjectExportScope}");
            sb.AppendLine(
                $"- Current project scope: {diff.CurrentSnapshot.ProjectExportScope}");
            sb.AppendLine(
                $"- Previous include referenced projects: {diff.BaselineSnapshot.IncludeReferencedProjects}");
            sb.AppendLine(
                $"- Current include referenced projects: {diff.CurrentSnapshot.IncludeReferencedProjects}");
            sb.AppendLine(
                $"- Previous project count: {diff.BaselineSnapshot.Projects.Count}");
            sb.AppendLine(
                $"- Current project count: {diff.CurrentSnapshot.Projects.Count}");
        }

        sb.AppendLine();
        sb.AppendLine("## Changed Projects");
        sb.AppendLine();

        if (changedProjects.Count == 0) {
            sb.AppendLine("- _(none)_");
        } else {
            foreach (var project in changedProjects) {
                sb.AppendLine($"- {project}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Note");
        sb.AppendLine();
        sb.AppendLine(
            "This package is based on the previous CodeAtlas snapshot, not Git history.");

        return Write(
            directory,
            "00_snapshot-diff-overview.md",
            sb);
    }

    private static string ExportChangedFiles(
        SnapshotDiffResult diff,
        string directory) {
        var sb = new StringBuilder();

        sb.AppendLine("# Changed Files");
        sb.AppendLine();

        AppendChangedFileSection(
            sb,
            "Added",
            diff,
            SnapshotChangeKind.Added);

        AppendChangedFileSection(
            sb,
            "Modified",
            diff,
            SnapshotChangeKind.Modified);

        AppendChangedFileSection(
            sb,
            "Deleted",
            diff,
            SnapshotChangeKind.Deleted);

        return Write(
            directory,
            "01_changed-files.md",
            sb);
    }

    private static string ExportChangedContent(
        SolutionAnalysisResult result,
        SnapshotDiffResult diff,
        string directory,
        AnalyzerOptions options) {
        var changedByKey = diff.ChangedFiles
            .ToDictionary(
                x => BuildKey(x.ProjectName, x.RelativePath),
                x => x,
                StringComparer.OrdinalIgnoreCase);

        var sb = new StringBuilder();

        sb.AppendLine("# Changed Content");
        sb.AppendLine();

        if (!options.IncludeChangedFileContent) {
            sb.AppendLine(
                "Changed file content is disabled by the current run options.");

            if (options.IncludeDeletedFileEntries) {
                AppendDeletedFiles(sb, diff);
            }

            return Write(
                directory,
                "02_changed-content.md",
                sb);
        }

        var writtenCount = 0;

        foreach (var file in result.SolutionLevelFiles
                     .OrderBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
            var key = BuildKey(
                SolutionLevelProjectName,
                file.RelativeFilePath);

            if (!changedByKey.TryGetValue(key, out var diffFile)) {
                continue;
            }

            AppendNonCodeFileContent(
                sb,
                SolutionLevelProjectName,
                file,
                diffFile,
                options);

            writtenCount++;
        }

        foreach (var project in result.Projects
                     .OrderBy(x => x.ProjectName, StringComparer.Ordinal)) {
            foreach (var file in project.CodeFiles
                         .OrderByDescending(x => x.RiskScore)
                         .ThenBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
                var key = BuildKey(
                    project.ProjectName,
                    file.RelativeFilePath);

                if (!changedByKey.TryGetValue(key, out var diffFile)) {
                    continue;
                }

                AppendCodeFileContent(
                    sb,
                    project.ProjectName,
                    file,
                    diffFile,
                    options);

                writtenCount++;
            }

            foreach (var file in project.NonCodeFiles
                         .OrderBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
                var key = BuildKey(
                    project.ProjectName,
                    file.RelativeFilePath);

                if (!changedByKey.TryGetValue(key, out var diffFile)) {
                    continue;
                }

                AppendNonCodeFileContent(
                    sb,
                    project.ProjectName,
                    file,
                    diffFile,
                    options);

                writtenCount++;
            }
        }

        if (writtenCount == 0) {
            sb.AppendLine("- _(No added or modified files in current source)_");
            sb.AppendLine();
        }

        if (options.IncludeDeletedFileEntries) {
            AppendDeletedFiles(sb, diff);
        }

        return Write(
            directory,
            "02_changed-content.md",
            sb);
    }

    private static string ExportReviewPrompt(
        SnapshotDiffResult diff,
        string directory) {
        var changedFiles = diff.ChangedFiles.ToList();
        var sb = new StringBuilder();

        sb.AppendLine("# Diff Review Prompt");
        sb.AppendLine();
        sb.AppendLine(
            "You are reviewing only the files changed since the previous CodeAtlas snapshot.");
        sb.AppendLine();
        sb.AppendLine("Important:");
        sb.AppendLine(
            "- Do not assume unchanged files were provided in full.");
        sb.AppendLine(
            "- Focus on whether the changes are consistent with the existing architecture.");
        sb.AppendLine(
            "- Use the project and namespace context as architectural hints.");
        sb.AppendLine(
            "- If context is insufficient, explicitly say what additional file or project is needed.");
        sb.AppendLine(
            "- Prioritize concrete risks, regressions, responsibility drift, dependency direction issues, and maintainability problems.");
        sb.AppendLine();
        sb.AppendLine("## Change Summary");
        sb.AppendLine();
        sb.AppendLine($"- Changed files: {changedFiles.Count}");
        sb.AppendLine(
            $"- Added: {changedFiles.Count(x => x.ChangeKind == SnapshotChangeKind.Added)}");
        sb.AppendLine(
            $"- Modified: {changedFiles.Count(x => x.ChangeKind == SnapshotChangeKind.Modified)}");
        sb.AppendLine(
            $"- Deleted: {changedFiles.Count(x => x.ChangeKind == SnapshotChangeKind.Deleted)}");

        return Write(
            directory,
            "03_diff-review-prompt.md",
            sb);
    }

    private static void AppendChangedFileSection(
        StringBuilder sb,
        string title,
        SnapshotDiffResult diff,
        SnapshotChangeKind kind) {
        sb.AppendLine($"## {title}");
        sb.AppendLine();

        var files = diff.ChangedFiles
            .Where(x => x.ChangeKind == kind)
            .OrderBy(x => x.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count == 0) {
            sb.AppendLine("- _(none)_");
        } else {
            foreach (var file in files) {
                var project = string.IsNullOrWhiteSpace(file.ProjectName)
                    ? ""
                    : $" ({file.ProjectName})";

                sb.AppendLine(
                    $"- {Normalize(file.RelativePath)}{project}");
            }
        }

        sb.AppendLine();
    }

    private static void AppendCodeFileContent(
        StringBuilder sb,
        string projectName,
        CodeFileAnalysisResult file,
        SnapshotDiffFile diffFile,
        AnalyzerOptions options) {
        sb.AppendLine($"## Project: {projectName}");
        sb.AppendLine();
        sb.AppendLine($"### File: {Normalize(file.RelativeFilePath)}");
        sb.AppendLine();
        sb.AppendLine($"- ChangeKind: {diffFile.ChangeKind}");
        sb.AppendLine($"- RiskScore: **{file.RiskScore}**");

        if (file.RiskReasons.Count > 0) {
            sb.AppendLine(
                $"- RiskReasons: {string.Join(" / ", file.RiskReasons)}");
        }

        sb.AppendLine();

        var chunks = file.CodeChunks.Count > 0
            ? file.CodeChunks
                .Select(x => new CodeFileChunk {
                    Index = x.Index,
                    Kind = x.Kind,
                    Hint = x.Hint,
                    Content = ContentMasker.Mask(x.Content, options)
                })
                .ToList()
            : [
                new CodeFileChunk {
                    Index = 1,
                    Kind = "File",
                    Hint = "Whole file",
                    Content = ContentMasker.Mask(
                        file.SourceCode,
                        options)
                }
            ];

        for (var i = 0; i < chunks.Count; i++) {
            var chunk = chunks[i];
            var suffix = chunks.Count > 1
                ? $" (Chunk {i + 1}/{chunks.Count})"
                : "";

            sb.AppendLine($"#### Chunk{suffix}");
            sb.AppendLine();
            sb.AppendLine($"- ChunkKind: {chunk.Kind}");
            sb.AppendLine($"- ChunkHint: {chunk.Hint}");
            sb.AppendLine($"- ChunkLength: {chunk.Content.Length}");
            sb.AppendLine();
            sb.AppendLine($"```{GetFence(file.FilePath)}");
            sb.AppendLine(chunk.Content.TrimEnd());
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }
    }

    private static void AppendNonCodeFileContent(
        StringBuilder sb,
        string projectName,
        NonCodeFileAnalysisResult file,
        SnapshotDiffFile diffFile,
        AnalyzerOptions options) {
        var masked = ContentMasker.Mask(
            file.Content,
            options);

        var chunks = TextChunker.Split(
            masked,
            options.MaxCharsPerChunk);

        sb.AppendLine($"## Project: {projectName}");
        sb.AppendLine();
        sb.AppendLine($"### File: {Normalize(file.RelativeFilePath)}");
        sb.AppendLine();
        sb.AppendLine($"- ChangeKind: {diffFile.ChangeKind}");
        sb.AppendLine();

        for (var i = 0; i < chunks.Count; i++) {
            var suffix = chunks.Count > 1
                ? $" (Part {i + 1}/{chunks.Count})"
                : "";

            sb.AppendLine($"#### Content{suffix}");
            sb.AppendLine();
            sb.AppendLine($"```{GetFence(file.FilePath)}");
            sb.AppendLine(chunks[i].TrimEnd());
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }
    }

    private static void AppendDeletedFiles(
        StringBuilder sb,
        SnapshotDiffResult diff) {
        var deletedFiles = diff.ChangedFiles
            .Where(x => x.ChangeKind == SnapshotChangeKind.Deleted)
            .OrderBy(x => x.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (deletedFiles.Count == 0) {
            return;
        }

        sb.AppendLine("## Deleted Files");
        sb.AppendLine();

        foreach (var file in deletedFiles) {
            sb.AppendLine($"### File: {Normalize(file.RelativePath)}");
            sb.AppendLine();
            sb.AppendLine("- ChangeKind: Deleted");

            if (!string.IsNullOrWhiteSpace(file.ProjectName)) {
                sb.AppendLine($"- Project: {file.ProjectName}");
            }

            if (!string.IsNullOrWhiteSpace(file.PreviousHash)) {
                sb.AppendLine($"- PreviousHash: {file.PreviousHash}");
            }

            sb.AppendLine("- Current file does not exist.");
            sb.AppendLine();
        }
    }

    private static string BuildKey(
        string? projectName,
        string relativePath) {
        return CodeAtlasSnapshotComparer.BuildFileKey(
            projectName,
            relativePath);
    }

    private static string GetFence(string filePath) {
        return Path.GetExtension(filePath).ToLowerInvariant() switch {
            ".cs" => "csharp",
            ".csproj" => "xml",
            ".props" => "xml",
            ".targets" => "xml",
            ".config" => "xml",
            ".json" => "json",
            ".md" => "markdown",
            ".sln" => "text",
            _ => "text"
        };
    }

    private static void DeletePreviousMarkdownFiles(
        string directory) {
        foreach (var path in Directory.EnumerateFiles(
                     directory,
                     "*.md",
                     SearchOption.TopDirectoryOnly)) {
            File.Delete(path);
        }
    }

    private static string Write(
        string directory,
        string fileName,
        StringBuilder sb) {
        var path = Path.Combine(directory, fileName);

        File.WriteAllText(
            path,
            sb.ToString(),
            new UTF8Encoding(false));

        return path;
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');

    private static string FormatDate(DateTimeOffset? value)
        => value.HasValue
            ? value.Value.ToString("yyyy-MM-dd HH:mm:ss zzz")
            : "(none)";
}
