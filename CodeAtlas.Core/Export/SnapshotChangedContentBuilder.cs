using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal static class SnapshotChangedContentBuilder {
    private const string SolutionLevelProjectName = "(solution)";

    public static string Build(SolutionAnalysisResult result, SnapshotDiffResult diff, AnalyzerOptions options) {
        using var writer = new StringWriter();
        Write(writer, result, diff, options);
        return writer.ToString();
    }

    public static void Write(TextWriter builder, SolutionAnalysisResult result, SnapshotDiffResult diff, AnalyzerOptions options, CancellationToken cancellationToken = default) {
        builder.AppendLine("# Changed Content");
        builder.AppendLine();

        if (!options.IncludeChangedFileContent) {
            builder.AppendLine("Changed file content is disabled by the current run options.");
            if (options.IncludeDeletedFileEntries) {
                AppendDeletedFiles(builder, diff);
            }

            return;
        }

        var changedByKey = diff.ChangedFiles.ToDictionary(file => BuildKey(file.ProjectName, file.RelativePath), file => file, StringComparer.OrdinalIgnoreCase);
        var writtenCount = AppendCurrentFiles(builder, result, changedByKey, options, cancellationToken);

        if (writtenCount == 0) {
            builder.AppendLine("- _(No added or modified files in current source)_");
            builder.AppendLine();
        }

        if (options.IncludeDeletedFileEntries) {
            AppendDeletedFiles(builder, diff);
        }
    }

    private static int AppendCurrentFiles(TextWriter builder, SolutionAnalysisResult result, IReadOnlyDictionary<string, SnapshotDiffFile> changedByKey, AnalyzerOptions options, CancellationToken cancellationToken) {
        var writtenCount = 0;
        var writtenProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in result.SolutionLevelFiles.OrderBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryGetChange(changedByKey, SolutionLevelProjectName, file.RelativeFilePath, out var change)) {
                AppendProjectHeader(builder, SolutionLevelProjectName, writtenProjects);
                AppendNonCodeFile(builder, file, change, options, cancellationToken);
                writtenCount++;
            }
        }

        foreach (var project in result.Projects.OrderBy(project => project.ProjectName, StringComparer.Ordinal)) {
            foreach (var file in project.CodeFiles.OrderByDescending(file => file.RiskScore).ThenBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
                cancellationToken.ThrowIfCancellationRequested();
                if (TryGetChange(changedByKey, project.ProjectName, file.RelativeFilePath, out var change)) {
                    AppendProjectHeader(builder, project.ProjectName, writtenProjects);
                    AppendCodeFile(builder, file, change, options, cancellationToken);
                    writtenCount++;
                }
            }

            foreach (var file in project.NonCodeFiles.OrderBy(file => file.RelativeFilePath, StringComparer.Ordinal)) {
                cancellationToken.ThrowIfCancellationRequested();
                if (TryGetChange(changedByKey, project.ProjectName, file.RelativeFilePath, out var change)) {
                    AppendProjectHeader(builder, project.ProjectName, writtenProjects);
                    AppendNonCodeFile(builder, file, change, options, cancellationToken);
                    writtenCount++;
                }
            }
        }

        return writtenCount;
    }

    private static void AppendCodeFile(TextWriter builder, CodeFileAnalysisResult file, SnapshotDiffFile change, AnalyzerOptions options, CancellationToken cancellationToken) {
        AppendFileHeader(builder, file.RelativeFilePath, change.ChangeKind);
        builder.AppendLine($"- RiskScore: **{file.RiskScore}**");
        if (file.RiskReasons.Count > 0) {
            builder.AppendLine($"- RiskReasons: {string.Join(" / ", file.RiskReasons)}");
        }

        builder.AppendLine();
        var chunks = RoslynTextChunker.Split(file, options.MaxCharsPerChunk, cancellationToken);

        for (var index = 0; index < chunks.Count; index++) {
            cancellationToken.ThrowIfCancellationRequested();
            var chunk = chunks[index];
            var content = ContentMasker.Mask(chunk.Content, options);
            var suffix = chunks.Count > 1 ? $" (Chunk {index + 1}/{chunks.Count})" : "";
            builder.AppendLine($"#### Chunk{suffix}");
            builder.AppendLine();
            builder.AppendLine($"- ChunkKind: {chunk.Kind}");
            builder.AppendLine($"- ChunkHint: {chunk.Hint}");
            builder.AppendLine($"- ChunkLength: {content.Length}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, content);
            AppendSeparator(builder);
        }
    }

    private static void AppendNonCodeFile(TextWriter builder, NonCodeFileAnalysisResult file, SnapshotDiffFile change, AnalyzerOptions options, CancellationToken cancellationToken) {
        AppendFileHeader(builder, file.RelativeFilePath, change.ChangeKind);
        var content = ContentMasker.Mask(file.Content, options);
        var chunks = TextChunker.Split(content, options.MaxCharsPerChunk, cancellationToken);

        for (var index = 0; index < chunks.Count; index++) {
            cancellationToken.ThrowIfCancellationRequested();
            var suffix = chunks.Count > 1 ? $" (Part {index + 1}/{chunks.Count})" : "";
            builder.AppendLine($"#### Content{suffix}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunks[index]);
            AppendSeparator(builder);
        }
    }

    private static void AppendProjectHeader(TextWriter builder, string projectName, ISet<string> writtenProjects) {
        if (!writtenProjects.Add(projectName)) {
            return;
        }

        builder.AppendLine($"## Project: {projectName}");
        builder.AppendLine();
    }

    private static void AppendFileHeader(TextWriter builder, string relativePath, SnapshotChangeKind changeKind) {
        builder.AppendLine($"### File: {MarkdownFormatting.NormalizePath(relativePath)}");
        builder.AppendLine();
        builder.AppendLine($"- ChangeKind: {changeKind}");
    }

    private static void AppendDeletedFiles(TextWriter builder, SnapshotDiffResult diff) {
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

    private static void AppendSeparator(TextWriter builder) {
        builder.AppendLine();
        builder.AppendLine("---");
        builder.AppendLine();
    }
}
