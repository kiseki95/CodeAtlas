using System.Text;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal static class SnapshotChangedContentBuilder {
    private const string SolutionLevelProjectName = "(solution)";

    public static string Build(SolutionAnalysisResult result, SnapshotDiffResult diff, AnalyzerOptions options) {
        var builder = new StringBuilder();
        builder.AppendLine("# Changed Content");
        builder.AppendLine();

        if (!options.IncludeChangedFileContent) {
            builder.AppendLine("Changed file content is disabled by the current run options.");
            if (options.IncludeDeletedFileEntries) {
                AppendDeletedFiles(builder, diff);
            }

            return builder.ToString();
        }

        var changedByKey = diff.ChangedFiles.ToDictionary(file => BuildKey(file.ProjectName, file.RelativePath), file => file, StringComparer.OrdinalIgnoreCase);
        var writtenCount = AppendCurrentFiles(builder, result, changedByKey, options);

        if (writtenCount == 0) {
            builder.AppendLine("- _(No added or modified files in current source)_");
            builder.AppendLine();
        }

        if (options.IncludeDeletedFileEntries) {
            AppendDeletedFiles(builder, diff);
        }

        return builder.ToString();
    }

    private static int AppendCurrentFiles(StringBuilder builder, SolutionAnalysisResult result, IReadOnlyDictionary<string, SnapshotDiffFile> changedByKey, AnalyzerOptions options) {
        var writtenCount = 0;
        var writtenProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in result.SolutionLevelFiles.OrderBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
            if (TryGetChange(changedByKey, SolutionLevelProjectName, file.RelativeFilePath, out var change)) {
                AppendProjectHeader(builder, SolutionLevelProjectName, writtenProjects);
                AppendNonCodeFile(builder, file, change, options);
                writtenCount++;
            }
        }

        foreach (var project in result.Projects.OrderBy(project => project.ProjectName, StringComparer.Ordinal)) {
            foreach (var file in project.CodeFiles.OrderByDescending(file => file.RiskScore).ThenBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
                if (TryGetChange(changedByKey, project.ProjectName, file.RelativeFilePath, out var change)) {
                    AppendProjectHeader(builder, project.ProjectName, writtenProjects);
                    AppendCodeFile(builder, file, change, options);
                    writtenCount++;
                }
            }

            foreach (var file in project.NonCodeFiles.OrderBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
                if (TryGetChange(changedByKey, project.ProjectName, file.RelativeFilePath, out var change)) {
                    AppendProjectHeader(builder, project.ProjectName, writtenProjects);
                    AppendNonCodeFile(builder, file, change, options);
                    writtenCount++;
                }
            }
        }

        return writtenCount;
    }

    private static void AppendCodeFile(StringBuilder builder, CodeFileAnalysisResult file, SnapshotDiffFile change, AnalyzerOptions options) {
        AppendFileHeader(builder, file.RelativeFilePath, change.ChangeKind);
        builder.AppendLine($"- RiskScore: **{file.RiskScore}**");
        if (file.RiskReasons.Count > 0) {
            builder.AppendLine($"- RiskReasons: {string.Join(" / ", file.RiskReasons)}");
        }

        builder.AppendLine();
        var chunks = file.CodeChunks.Count > 0
            ? file.CodeChunks.Select(chunk => new CodeFileChunk { Index = chunk.Index, Kind = chunk.Kind, Hint = chunk.Hint, Content = ContentMasker.Mask(chunk.Content, options) }).ToArray()
            : [new CodeFileChunk {
                Index = 1,
                Kind = "File",
                Hint = "Whole file",
                Content = ContentMasker.Mask(file.SourceCode, options)
            }];

        for (var index = 0; index < chunks.Length; index++) {
            var chunk = chunks[index];
            var suffix = chunks.Length > 1 ? $" (Chunk {index + 1}/{chunks.Length})" : "";
            builder.AppendLine($"#### Chunk{suffix}");
            builder.AppendLine();
            builder.AppendLine($"- ChunkKind: {chunk.Kind}");
            builder.AppendLine($"- ChunkHint: {chunk.Hint}");
            builder.AppendLine($"- ChunkLength: {chunk.Content.Length}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunk.Content);
            AppendSeparator(builder);
        }
    }

    private static void AppendNonCodeFile(StringBuilder builder, NonCodeFileAnalysisResult file, SnapshotDiffFile change, AnalyzerOptions options) {
        AppendFileHeader(builder, file.RelativeFilePath, change.ChangeKind);
        var content = ContentMasker.Mask(file.Content, options);
        var chunks = TextChunker.Split(content, options.MaxCharsPerChunk);

        for (var index = 0; index < chunks.Count; index++) {
            var suffix = chunks.Count > 1 ? $" (Part {index + 1}/{chunks.Count})" : "";
            builder.AppendLine($"#### Content{suffix}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunks[index]);
            AppendSeparator(builder);
        }
    }

    private static void AppendProjectHeader(StringBuilder builder, string projectName, ISet<string> writtenProjects) {
        if (!writtenProjects.Add(projectName)) {
            return;
        }

        builder.AppendLine($"## Project: {projectName}");
        builder.AppendLine();
    }

    private static void AppendFileHeader(StringBuilder builder, string relativePath, SnapshotChangeKind changeKind) {
        builder.AppendLine($"### File: {MarkdownFormatting.NormalizePath(relativePath)}");
        builder.AppendLine();
        builder.AppendLine($"- ChangeKind: {changeKind}");
    }

    private static void AppendDeletedFiles(StringBuilder builder, SnapshotDiffResult diff) {
        var files = diff.ChangedFiles.Where(file => file.ChangeKind == SnapshotChangeKind.Deleted)
            .OrderBy(file => file.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length == 0) {
            return;
        }

        builder.AppendLine("## Deleted Files");
        builder.AppendLine();
        foreach (var file in files) {
            builder.AppendLine($"### File: {MarkdownFormatting.NormalizePath(file.RelativePath)}");
            builder.AppendLine();
            builder.AppendLine("- ChangeKind: Deleted");
            if (!string.IsNullOrWhiteSpace(file.ProjectName)) {
                builder.AppendLine($"- Project: {file.ProjectName}");
            }
            if (!string.IsNullOrWhiteSpace(file.PreviousHash)) {
                builder.AppendLine($"- PreviousHash: {file.PreviousHash}");
            }
            builder.AppendLine("- Current file does not exist.");
            builder.AppendLine();
        }
    }

    private static bool TryGetChange(IReadOnlyDictionary<string, SnapshotDiffFile> changedByKey, string projectName, string relativePath, out SnapshotDiffFile change) {
        return changedByKey.TryGetValue(BuildKey(projectName, relativePath), out change!);
    }

    private static string BuildKey(string? projectName, string relativePath) {
        return CodeAtlasSnapshotComparer.BuildFileKey(projectName, relativePath);
    }

    private static void AppendSeparator(StringBuilder builder) {
        builder.AppendLine();
        builder.AppendLine("---");
        builder.AppendLine();
    }
}
