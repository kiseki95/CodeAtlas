using SolutionAnalyzer.Core;
using SolutionAnalyzer.Infrastructure;
using SolutionAnalyzer.Models;
using System.Text;

namespace SolutionAnalyzer.Export;

internal static class MarkdownExporter {
    public static void Export(SolutionAnalysisResult result, string outputDir, AnalyzerOptionsEx options) {
        ExportSolutionOverview(result, outputDir);

        var index = 1;
        foreach (var project in result.Projects.OrderBy(p => p.ProjectName)) {
            var fileName = $"{index:D2}_{SanitizeFileName(project.ProjectName)}.md";
            var path = Path.Combine(outputDir, fileName);
            File.WriteAllText(path, BuildProjectMarkdown(project, options), new UTF8Encoding(false));
            index++;
        }
    }

    private static void ExportSolutionOverview(SolutionAnalysisResult result, string outputDir) {
        var sb = new StringBuilder();

        sb.AppendLine("# ソリューション概要");
        sb.AppendLine();
        sb.AppendLine($"- ソリューション名: {result.SolutionName}");
        sb.AppendLine($"- プロジェクト数: {result.Projects.Count}");
        sb.AppendLine($"- 生成日時: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();

        sb.AppendLine("## プロジェクト一覧");
        sb.AppendLine();
        foreach (var p in result.Projects.OrderBy(p => p.ProjectName)) {
            var layer = p.LayerName is null ? "" : $" [{p.LayerName}]";
            sb.AppendLine($"- **{p.ProjectName}**{layer} : {NormalizeSlashes(p.RelativeProjectPath)}");
        }

        sb.AppendLine();
        sb.AppendLine("## プロジェクト依存");
        sb.AppendLine();
        foreach (var p in result.Projects.OrderBy(p => p.ProjectName)) {
            var refs = p.ProjectReferences.Count == 0
                ? "_(なし)_"
                : string.Join(", ", p.ProjectReferences.OrderBy(x => x));
            sb.AppendLine($"- **{p.ProjectName}** -> {refs}");
        }

        sb.AppendLine();
        sb.AppendLine("## 依存方向違反");
        sb.AppendLine();
        if (result.DependencyViolations.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var v in result.DependencyViolations.OrderBy(x => x.FromProject).ThenBy(x => x.ToProject)) {
                sb.AppendLine($"- **{v.FromProject} [{v.FromLayer}]** -> **{v.ToProject} [{v.ToLayer}]**");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## ソリューション補助ファイル");
        sb.AppendLine();
        if (result.SolutionLevelFiles.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var file in result.SolutionLevelFiles.OrderBy(x => x.RelativeFilePath)) {
                sb.AppendLine($"- {NormalizeSlashes(file.RelativeFilePath)}");
            }
        }

        var path = Path.Combine(outputDir, "00_Solution_Overview.md");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    private static string BuildProjectMarkdown(ProjectAnalysisResult project, AnalyzerOptionsEx options) {
        var sb = new StringBuilder();

        sb.AppendLine($"# {project.ProjectName}");
        sb.AppendLine();
        sb.AppendLine($"- プロジェクト: {NormalizeSlashes(project.RelativeProjectPath)}");
        sb.AppendLine($"- レイヤー: {project.LayerName ?? "(未判定)"}");
        sb.AppendLine($"- コードファイル数: {project.CodeFiles.Count}");
        sb.AppendLine($"- 補助ファイル数: {project.NonCodeFiles.Count}");
        sb.AppendLine($"- 生成日時: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();

        sb.AppendLine("## AIレビュー観点");
        sb.AppendLine();
        sb.AppendLine("- レイヤー構造と依存方向");
        sb.AppendLine("- interface と implementation の対応");
        sb.AppendLine("- 継承の妥当性");
        sb.AppendLine("- DI 登録の集中度と責務分離");
        sb.AppendLine("- 独自DIラッパーの肥大化");
        sb.AppendLine("- namespace 境界の一貫性");
        sb.AppendLine("- 重複実装や過剰な依存");
        sb.AppendLine("- 設定値や秘匿情報の漏れ");
        sb.AppendLine();

        sb.AppendLine("## ProjectReference");
        sb.AppendLine();
        if (project.ProjectReferences.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var reference in project.ProjectReferences.OrderBy(x => x)) {
                sb.AppendLine($"- {reference}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Namespace マップ");
        sb.AppendLine();
        WriteMultiMap(sb, project.NamespaceMap);

        sb.AppendLine();
        sb.AppendLine("## using 依存集計");
        sb.AppendLine();
        if (project.UsingCounts.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var pair in project.UsingCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key)) {
                sb.AppendLine($"- **{pair.Key}** : {pair.Value}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## インターフェース実装マップ");
        sb.AppendLine();
        WriteMultiMap(sb, project.InterfaceMap);

        sb.AppendLine();
        sb.AppendLine("## 継承マップ");
        sb.AppendLine();
        WriteMultiMap(sb, project.InheritanceMap);

        sb.AppendLine();
        sb.AppendLine("## Namespace 依存マップ");
        sb.AppendLine();
        WriteMultiMap(sb, project.NamespaceDependencyMap);

        sb.AppendLine();
        sb.AppendLine("## クラス依存マップ");
        sb.AppendLine();
        WriteMultiMap(sb, project.ClassDependencyMap);

        sb.AppendLine();
        sb.AppendLine("## DI 登録候補");
        sb.AppendLine();
        if (project.DiRegistrations.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var di in project.DiRegistrations.OrderBy(x => x.FileName).ThenBy(x => x.LineNumber)) {
                var impl = string.IsNullOrWhiteSpace(di.ImplementationType) ? "" : $" -> {di.ImplementationType}";
                sb.AppendLine($"- **{di.Kind}** : {di.FileName}:{di.LineNumber} : {di.ServiceType}{impl}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## 独自DIラッパー候補");
        sb.AppendLine();
        if (project.DiWrapperCandidates.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var w in project.DiWrapperCandidates.OrderBy(x => x.FileName).ThenBy(x => x.LineNumber)) {
                sb.AppendLine($"- **{w.ContainingType}.{w.MethodName}** : {w.FileName}:{w.LineNumber}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## コードファイル一覧");
        sb.AppendLine();
        foreach (var file in project.CodeFiles.OrderBy(x => x.RelativeFilePath)) {
            sb.AppendLine($"- {NormalizeSlashes(file.RelativeFilePath)}");
        }

        sb.AppendLine();
        sb.AppendLine("## 補助ファイル一覧");
        sb.AppendLine();
        if (project.NonCodeFiles.Count == 0) {
            sb.AppendLine("- _(なし)_");
        } else {
            foreach (var file in project.NonCodeFiles.OrderBy(x => x.RelativeFilePath)) {
                sb.AppendLine($"- {NormalizeSlashes(file.RelativeFilePath)}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        foreach (var file in project.NonCodeFiles.OrderBy(x => x.RelativeFilePath)) {
            AppendFileContent(sb, file.FilePath, file.RelativeFilePath, file.Content, options);
        }

        foreach (var file in project.CodeFiles.OrderBy(x => x.RelativeFilePath)) {
            AppendFileContent(sb, file.FilePath, file.RelativeFilePath, file.SourceCode, options);
        }

        return sb.ToString();
    }

    private static void AppendFileContent(
        StringBuilder sb,
        string filePath,
        string relativePath,
        string content,
        AnalyzerOptionsEx options) {
        var masked = ContentMasker.Mask(content, options);
        var chunks = TextChunker.Split(masked, options.MaxCharsPerChunk);

        for (var i = 0; i < chunks.Count; i++) {
            var suffix = chunks.Count > 1 ? $" (Part {i + 1}/{chunks.Count})" : "";
            sb.AppendLine($"## File: {NormalizeSlashes(relativePath)}{suffix}");
            sb.AppendLine();
            sb.AppendLine($"```{GetFence(filePath)}");
            sb.AppendLine(chunks[i].TrimEnd());
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }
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

    private static void WriteMultiMap(StringBuilder sb, Dictionary<string, HashSet<string>> map) {
        if (map.Count == 0) {
            sb.AppendLine("- _(なし)_");
            return;
        }

        foreach (var pair in map.OrderBy(x => x.Key)) {
            var values = string.Join(", ", pair.Value.OrderBy(x => x));
            sb.AppendLine($"- **{pair.Key}** : {values}");
        }
    }

    private static string NormalizeSlashes(string path) => path.Replace('\\', '/');

    private static string SanitizeFileName(string name) {
        foreach (var c in Path.GetInvalidFileNameChars()) {
            name = name.Replace(c, '_');
        }

        return name.Replace(' ', '_');
    }
}