using CodeAtlas.Core.Models;
using CodeAtlas.Web.Models;

namespace CodeAtlas.Web.Services;

internal static class AnalysisFormValidator {
    public static void Validate(AnalysisFormModel model, IReadOnlyCollection<ProjectSelectionItem> projects) {
        if (!File.Exists(model.SolutionPath)) throw new FileNotFoundException("ソリューションファイルが見つかりません。", model.SolutionPath);
        if (string.IsNullOrWhiteSpace(model.OutputDirectory)) throw new InvalidOperationException("出力先フォルダーを指定してください。");
        if (model.MaxCharsPerChunk is < 1 or > 1_000_000) throw new InvalidOperationException("最大チャンク文字数は 1～1,000,000 の範囲で指定してください。");
        if (!Enum.IsDefined(model.TargetModel)) throw new InvalidOperationException("AI対象モデルが不正です。");
        var hasSelectedProject = projects.Any(project => project.Selected && project.Exists);
        if (model.ProjectExportScope == ProjectExportScope.SelectedProjects && !hasSelectedProject) throw new InvalidOperationException("対象プロジェクトを1つ以上選択してください。");
    }
}
