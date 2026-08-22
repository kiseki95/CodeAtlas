using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

internal static class AnalyzerRunRequestValidator {
    public static void Validate(AnalyzerRunRequest request) {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.SolutionPath)) {
            throw new InvalidOperationException("ソリューションファイルを指定してください。");
        }

        if (!File.Exists(request.SolutionPath)) {
            throw new FileNotFoundException("ソリューションファイルが見つかりません。", request.SolutionPath);
        }

        if (!SolutionFileSupport.IsSupported(request.SolutionPath)) {
            throw new InvalidOperationException("解析対象には .sln または .slnx ファイルを指定してください。");
        }

        if (string.IsNullOrWhiteSpace(request.OutputDirectory)) {
            throw new InvalidOperationException("出力先フォルダを指定してください。");
        }

        if (request.ProjectExportScope == ProjectExportScope.SelectedProjects &&
            request.SelectedProjectPaths.Count == 0) {
            throw new InvalidOperationException("選択プロジェクト出力では、対象プロジェクトを1つ以上指定してください。");
        }

        if (request.MaxCharsPerChunk <= 0) {
            throw new InvalidOperationException("最大チャンク文字数は 1 以上で指定してください。");
        }

        if (!Enum.IsDefined(request.OutputDetailMode)) {
            throw new InvalidOperationException("Markdown出力詳細度が不正です。");
        }

        if (!Enum.IsDefined(request.TargetModel)) {
            throw new InvalidOperationException("AI対象モデルが不正です。");
        }

        if (request.ReviewFullSourceRiskThreshold < 0) {
            throw new InvalidOperationException("レビュー最適化の全文出力リスク閾値は 0 以上で指定してください。");
        }

        ValidateSnapshotOptions(request);
        ValidateCompressionOptions(request);
    }

    private static void ValidateSnapshotOptions(AnalyzerRunRequest request) {
        if (request.SnapshotDiffMode != SnapshotDiffMode.AgainstSpecifiedSnapshot) {
            return;
        }

        if (string.IsNullOrWhiteSpace(request.BaselineSnapshotPath)) {
            throw new InvalidOperationException("基準スナップショットファイルを指定してください。");
        }

        if (!File.Exists(request.BaselineSnapshotPath)) {
            throw new FileNotFoundException("基準スナップショットファイルが見つかりません。", request.BaselineSnapshotPath);
        }
    }

    private static void ValidateCompressionOptions(AnalyzerRunRequest request) {
        if (request.CompressionMinimumOccurrenceCount < 2) {
            throw new InvalidOperationException("圧縮候補の最小出現回数は 2 以上で指定してください。");
        }

        if (request.CompressionMinimumEntryTokenSavings < 1) {
            throw new InvalidOperationException("辞書エントリ単位の最小削減トークン数は 1 以上で指定してください。");
        }

        if (request.CompressionMinimumTotalTokenSavings < 0) {
            throw new InvalidOperationException("全体の最小削減トークン数は 0 以上で指定してください。");
        }

        if (request.CompressionMinimumSavingsRatio is < 0 or > 1) {
            throw new InvalidOperationException("最小圧縮率は 0 以上 1 以下で指定してください。");
        }
    }
}
