using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Snapshot;

internal static class SnapshotCompatibilityValidator {
    public static void Validate(CodeAtlasSnapshot baseline, CodeAtlasSnapshot current) {
        if (baseline.SchemaVersion != current.SchemaVersion) {
            throw new InvalidOperationException(
                $"スナップショットのスキーマバージョンが一致しません。Previous={baseline.SchemaVersion}, Current={current.SchemaVersion}");
        }

        if (!string.Equals(baseline.ToolName, current.ToolName, StringComparison.Ordinal)) {
            throw new InvalidOperationException("基準スナップショットは別のツールで生成されています。");
        }

        if (!string.Equals(baseline.SolutionName, current.SolutionName, StringComparison.OrdinalIgnoreCase)) {
            throw new InvalidOperationException($"基準スナップショットは別のソリューションで生成されています。Previous={baseline.SolutionName}, Current={current.SolutionName}");
        }

        if (!string.Equals(baseline.ProjectExportScope, current.ProjectExportScope, StringComparison.Ordinal)) {
            throw new InvalidOperationException($"前回と今回でプロジェクト出力範囲が異なります。Previous={baseline.ProjectExportScope}, Current={current.ProjectExportScope}");
        }

        if (baseline.IncludeReferencedProjects != current.IncludeReferencedProjects) {
            throw new InvalidOperationException("前回と今回で「参照プロジェクトを含める」の設定が異なります。");
        }

        var previousProjects = baseline.Projects.Select(BuildProjectIdentity).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var currentProjects = current.Projects.Select(BuildProjectIdentity).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!previousProjects.SetEquals(currentProjects)) {
            var added = currentProjects.Except(previousProjects, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

            var removed = previousProjects.Except(currentProjects, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

            throw new InvalidOperationException(
                "前回と今回で対象プロジェクトが異なるため、正確な差分を生成できません。" +
                Environment.NewLine +
                $"追加: {Format(added)}" +
                Environment.NewLine +
                $"除外: {Format(removed)}");
        }
    }

    private static string BuildProjectIdentity(ProjectSnapshot project) => $"{project.ProjectName}|{Normalize(project.RelativeProjectPath)}";

    private static string Normalize(string path) => path.Replace('\\', '/');

    private static string Format(IEnumerable<string> values) {
        var list = values.ToList();
        return list.Count == 0 ? "(なし)" : string.Join(", ", list);
    }
}