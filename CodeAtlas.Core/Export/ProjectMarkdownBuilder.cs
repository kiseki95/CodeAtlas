using System.Text;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal static class ProjectMarkdownBuilder {
    public static string Build(ProjectAnalysisResult project, AnalyzerOptions options, ReviewExportContext reviewContext) {
        var builder = new StringBuilder();

        AppendHeader(builder, project, options);
        if (options.IsReviewOptimized) {
            AppendReviewArchitectureMaps(builder, project);
        } else {
            AppendArchitectureMaps(builder, project);
            AppendFileLists(builder, project);
        }

        builder.AppendLine();
        builder.AppendLine("---");
        builder.AppendLine();

        foreach (var file in project.NonCodeFiles.OrderBy(file => file.RelativeFilePath)) {
            AppendNonCodeFile(builder, file, options, reviewContext.ClassifyNonCodeFile(project.ProjectName, file, options));
        }

        foreach (var file in project.CodeFiles.OrderByDescending(file => file.RiskScore).ThenBy(file => file.RelativeFilePath)) {
            AppendCodeFile(builder, file, options, reviewContext.ClassifyCodeFile(project.ProjectName, file, options));
        }

        return builder.ToString();
    }

    private static void AppendHeader(StringBuilder builder, ProjectAnalysisResult project, AnalyzerOptions options) {
        builder.AppendLine($"# {project.ProjectName}");
        builder.AppendLine();
        builder.AppendLine($"- プロジェクト: " + MarkdownFormatting.NormalizePath(project.RelativeProjectPath));
        builder.AppendLine($"- レイヤー: {project.LayerName ?? "(未判定)"}");
        builder.AppendLine($"- コードファイル数: {project.CodeFiles.Count}");
        builder.AppendLine($"- 補助ファイル数: {project.NonCodeFiles.Count}");

        if (options.IsReviewOptimized) {
            builder.AppendLine($"- 出力詳細度: {options.OutputDetailMode}");
        } else {
            builder.AppendLine($"- 生成日時: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            builder.AppendLine();
            builder.AppendLine("## AIレビュー観点");
            builder.AppendLine();

            foreach (var viewpoint in new[] {
                         "レイヤー構造と依存方向",
                         "interface と implementation の対応",
                         "継承の妥当性",
                         "DI 登録の集中度と責務分離",
                         "独自DIラッパーの肥大化",
                         "namespace 境界の一貫性",
                         "重複実装や過剰な依存",
                         "設定値や秘匿情報の漏れ"
                     }) {
                builder.AppendLine($"- {viewpoint}");
            }
        }

        builder.AppendLine();
        AppendPriorityFiles(builder, project);

        if (!options.IsReviewOptimized && !string.IsNullOrWhiteSpace(options.AdditionalReviewRequirements)) {
            builder.AppendLine("## AIレビュー追加要件");
            builder.AppendLine();
            builder.AppendLine(options.AdditionalReviewRequirements.Trim());
            builder.AppendLine();
        }
    }

    private static void AppendPriorityFiles(StringBuilder builder, ProjectAnalysisResult project) {
        builder.AppendLine("## Review Priority Top Files");
        builder.AppendLine();

        var files = project.CodeFiles.OrderByDescending(file => file.RiskScore).ThenBy(file => file.RelativeFilePath, StringComparer.Ordinal).Take(10).ToArray();

        if (files.Length == 0) {
            builder.AppendLine("- _(なし)_");
        } else {
            foreach (var file in files) {
                var reasons = file.RiskReasons.Count == 0 ? "-" : string.Join(" / ", file.RiskReasons);
                builder.AppendLine($"- **Score {file.RiskScore}** : " + MarkdownFormatting.NormalizePath(file.RelativeFilePath));
                builder.AppendLine($"  - {reasons}");
            }
        }

        builder.AppendLine();
    }

    private static void AppendReviewArchitectureMaps(StringBuilder builder, ProjectAnalysisResult project) {
        AppendCompactValues(builder, "ProjectReference", project.ProjectReferences.OrderBy(reference => reference));
        AppendCompactMultiMap(builder, "Namespace 依存マップ", project.NamespaceDependencyMap);
        AppendCompactMultiMap(builder, "インターフェース実装マップ", project.InterfaceMap);
        AppendCompactMultiMap(builder, "継承マップ", project.InheritanceMap);

        var highFanOutDependencies = project.ClassDependencyMap.Where(pair => pair.Value.Count >= 4).ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        AppendCompactMultiMap(builder, "クラス依存マップ（依存先4件以上）", highFanOutDependencies);

        if (project.DiRegistrations.Count > 0) {
            builder.AppendLine();
            builder.AppendLine("## DI 登録候補");
            builder.AppendLine();
            foreach (var registration in project.DiRegistrations.OrderBy(item => item.FileName).ThenBy(item => item.LineNumber)) {
                var implementation = string.IsNullOrWhiteSpace(registration.ImplementationType) ? "" : $" -> {registration.ImplementationType}";
                builder.AppendLine($"- {registration.Kind} {registration.ServiceType}{implementation} @ {registration.FileName}:{registration.LineNumber}");
            }
        }

        if (project.DiWrapperCandidates.Count > 0) {
            builder.AppendLine();
            builder.AppendLine("## 独自DIラッパー候補");
            builder.AppendLine();
            foreach (var wrapper in project.DiWrapperCandidates.OrderBy(item => item.FileName).ThenBy(item => item.LineNumber)) {
                builder.AppendLine($"- {wrapper.ContainingType}.{wrapper.MethodName} @ {wrapper.FileName}:{wrapper.LineNumber}");
            }
        }
    }

    private static void AppendArchitectureMaps(StringBuilder builder, ProjectAnalysisResult project) {
        builder.AppendLine("## Namespace Dependency Graph");
        builder.AppendLine();
        builder.AppendLine(DependencyGraphExporter.BuildProjectNamespaceGraph(project));
        builder.AppendLine();

        builder.AppendLine("## ProjectReference");
        builder.AppendLine();
        AppendValues(builder, project.ProjectReferences.OrderBy(reference => reference));

        AppendMultiMap(builder, "Namespace マップ", project.NamespaceMap);

        builder.AppendLine();
        builder.AppendLine("## using 依存集計");
        builder.AppendLine();
        if (project.UsingCounts.Count == 0) {
            builder.AppendLine("- _(なし)_");
        } else {
            foreach (var pair in project.UsingCounts.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key)) {
                builder.AppendLine($"- **{pair.Key}** : {pair.Value}");
            }
        }

        AppendMultiMap(builder, "インターフェース実装マップ", project.InterfaceMap);
        AppendMultiMap(builder, "継承マップ", project.InheritanceMap);
        AppendMultiMap(builder, "Namespace 依存マップ", project.NamespaceDependencyMap);
        AppendMultiMap(builder, "クラス依存マップ", project.ClassDependencyMap);

        builder.AppendLine();
        builder.AppendLine("## DI 登録候補");
        builder.AppendLine();
        if (project.DiRegistrations.Count == 0) {
            builder.AppendLine("- _(なし)_");
        } else {
            foreach (var registration in project.DiRegistrations.OrderBy(item => item.FileName).ThenBy(item => item.LineNumber)) {
                var implementation = string.IsNullOrWhiteSpace(registration.ImplementationType) ? "" : $" -> {registration.ImplementationType}";
                builder.AppendLine($"- **{registration.Kind}** : " + $"{registration.FileName}:{registration.LineNumber} : " + $"{registration.ServiceType}{implementation}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## 独自DIラッパー候補");
        builder.AppendLine();
        if (project.DiWrapperCandidates.Count == 0) {
            builder.AppendLine("- _(なし)_");
        } else {
            foreach (var wrapper in project.DiWrapperCandidates.OrderBy(item => item.FileName).ThenBy(item => item.LineNumber)) {
                builder.AppendLine($"- **{wrapper.ContainingType}.{wrapper.MethodName}** : " + $"{wrapper.FileName}:{wrapper.LineNumber}");
            }
        }
    }

    private static void AppendFileLists(StringBuilder builder, ProjectAnalysisResult project) {
        builder.AppendLine();
        builder.AppendLine("## コードファイル一覧");
        builder.AppendLine();
        foreach (var file in project.CodeFiles.OrderBy(file => file.RelativeFilePath)) {
            builder.AppendLine($"- {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}");
        }

        builder.AppendLine();
        builder.AppendLine("## 補助ファイル一覧");
        builder.AppendLine();
        AppendValues(builder, project.NonCodeFiles.OrderBy(file => file.RelativeFilePath).Select(file => MarkdownFormatting.NormalizePath(file.RelativeFilePath)));
    }

    private static void AppendNonCodeFile(StringBuilder builder, NonCodeFileAnalysisResult file, AnalyzerOptions options, ReviewFileDetail detail) {
        if (detail == ReviewFileDetail.ChangedContentReference) {
            AppendContentReference(builder, file.RelativeFilePath, null);
            return;
        }

        if (detail == ReviewFileDetail.Summary) {
            builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}");
            builder.AppendLine();
            builder.AppendLine("- Detail: Content omitted by ReviewOptimized mode");
            builder.AppendLine($"- Length: {file.Content.Length}");
            builder.AppendLine($"- ContentHash: {GetShortHash(file.Content)}");
            AppendSeparator(builder);
            return;
        }

        var content = ContentMasker.Mask(file.Content, options);
        var chunks = TextChunker.Split(content, options.MaxCharsPerChunk);

        for (var index = 0; index < chunks.Count; index++) {
            var suffix = chunks.Count > 1 ? $" (Part {index + 1}/{chunks.Count})" : "";
            builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}{suffix}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunks[index]);
            AppendSeparator(builder);
        }
    }

    private static void AppendCodeFile(StringBuilder builder, CodeFileAnalysisResult file, AnalyzerOptions options, ReviewFileDetail detail) {
        if (detail == ReviewFileDetail.ChangedContentReference) {
            AppendContentReference(builder, file.RelativeFilePath, file);
            return;
        }

        if (detail == ReviewFileDetail.Signature) {
            AppendCodeSignature(builder, file, options);
            return;
        }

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
            builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}{suffix}");
            builder.AppendLine();
            builder.AppendLine($"- RiskScore: **{file.RiskScore}**");
            if (file.RiskReasons.Count > 0) {
                builder.AppendLine($"- RiskReasons: {string.Join(" / ", file.RiskReasons)}");
            }

            builder.AppendLine($"- ChunkKind: {chunk.Kind}");
            builder.AppendLine($"- ChunkHint: {chunk.Hint}");
            builder.AppendLine($"- ChunkLength: {chunk.Content.Length}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunk.Content);
            AppendSeparator(builder);
        }
    }

    private static void AppendCodeSignature(StringBuilder builder, CodeFileAnalysisResult file, AnalyzerOptions options) {
        if (!CSharpReviewSignatureBuilder.TryBuild(file.SourceCode, out var signature)) {
            AppendCodeSummary(builder, file);
            return;
        }

        var maskedSignature = ContentMasker.Mask(signature, options);
        var chunks = TextChunker.Split(maskedSignature, options.MaxCharsPerChunk);
        for (var index = 0; index < chunks.Count; index++) {
            var suffix = chunks.Count > 1 ? $" (Part {index + 1}/{chunks.Count})" : "";
            builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}{suffix}");
            builder.AppendLine();
            builder.AppendLine("- Detail: Signature only; implementation omitted");
            AppendRisk(builder, file);
            builder.AppendLine($"- ContentHash: {GetShortHash(file.SourceCode)}");
            builder.AppendLine();
            MarkdownFormatting.AppendFencedContent(builder, file.FilePath, chunks[index]);
            AppendSeparator(builder);
        }
    }

    private static void AppendCodeSummary(StringBuilder builder, CodeFileAnalysisResult file) {
        builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(file.RelativeFilePath)}");
        builder.AppendLine();
        builder.AppendLine("- Detail: Summary only; signature unavailable because the source contains syntax errors");
        AppendRisk(builder, file);
        builder.AppendLine($"- ContentHash: {GetShortHash(file.SourceCode)}");
        if (file.Namespaces.Count > 0) {
            builder.AppendLine($"- Namespaces: {string.Join(", ", file.Namespaces.Order(StringComparer.Ordinal))}");
        }

        var dependencies = file.ClassDependencies.Select(dependency => dependency.DependencyTypeName).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Take(12).ToArray();
        if (dependencies.Length > 0) {
            builder.AppendLine($"- Dependencies: {string.Join(", ", dependencies)}");
        }
        AppendSeparator(builder);
    }

    private static void AppendContentReference(StringBuilder builder, string relativeFilePath, CodeFileAnalysisResult? file) {
        builder.AppendLine($"## File: {MarkdownFormatting.NormalizePath(relativeFilePath)}");
        builder.AppendLine();
        builder.AppendLine("- Detail: Full content is in diff-review/02_changed-content.md");
        if (file is not null) {
            AppendRisk(builder, file);
            builder.AppendLine($"- ContentHash: {GetShortHash(file.SourceCode)}");
        }
        AppendSeparator(builder);
    }

    private static void AppendRisk(StringBuilder builder, CodeFileAnalysisResult file) {
        builder.AppendLine($"- RiskScore: {file.RiskScore}");
        if (file.RiskReasons.Count > 0) {
            builder.AppendLine($"- RiskReasons: {string.Join(" / ", file.RiskReasons)}");
        }
    }

    private static string GetShortHash(string content) => SnapshotHashService.ComputeSha256(content)[..12];

    private static void AppendMultiMap(StringBuilder builder, string title, Dictionary<string, HashSet<string>> map) {
        builder.AppendLine();
        builder.AppendLine($"## {title}");
        builder.AppendLine();

        if (map.Count == 0) {
            builder.AppendLine("- _(なし)_");
            return;
        }

        foreach (var pair in map.OrderBy(pair => pair.Key)) {
            builder.AppendLine($"- **{pair.Key}** : " + string.Join(", ", pair.Value.OrderBy(value => value)));
        }
    }

    private static void AppendValues(StringBuilder builder, IEnumerable<string> values) {
        var items = values.ToArray();
        if (items.Length == 0) {
            builder.AppendLine("- _(なし)_");
            return;
        }

        foreach (var value in items) {
            builder.AppendLine($"- {value}");
        }
    }

    private static void AppendCompactValues(StringBuilder builder, string title, IEnumerable<string> values) {
        var items = values.ToArray();
        if (items.Length == 0) {
            return;
        }

        builder.AppendLine();
        builder.AppendLine($"## {title}");
        builder.AppendLine();
        foreach (var value in items) {
            builder.AppendLine($"- {value}");
        }
    }

    private static void AppendCompactMultiMap(StringBuilder builder, string title, IReadOnlyDictionary<string, HashSet<string>> map) {
        if (map.Count == 0) {
            return;
        }

        builder.AppendLine();
        builder.AppendLine($"## {title}");
        builder.AppendLine();
        foreach (var pair in map.OrderBy(pair => pair.Key, StringComparer.Ordinal)) {
            builder.AppendLine($"- {pair.Key} -> {string.Join(",", pair.Value.Order(StringComparer.Ordinal))}");
        }
    }

    private static void AppendSeparator(StringBuilder builder) {
        builder.AppendLine();
        builder.AppendLine("---");
        builder.AppendLine();
    }
}
