using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Services;

internal sealed class AnalysisOutputCoordinator {
    public async Task<AnalysisOutputPreparation> PrepareAsync(
        AnalyzerRunRequest request,
        SolutionAnalysisResult analysisResult,
        AnalyzerOptions options,
        string outputDirectory,
        CancellationToken cancellationToken = default) {
        MarkdownExporter.DeleteRedundantStandaloneGraphFiles(
            outputDirectory);

        var currentSnapshot = CodeAtlasSnapshotBuilder.Build(
            analysisResult,
            request.ProjectExportScope,
            request.IncludeReferencedProjects);

        var baselineSnapshot = await LoadBaselineAsync(
            request,
            outputDirectory,
            cancellationToken);

        IReadOnlyList<string> exportedMarkdownPaths;
        IReadOnlyList<string> exportedReviewPackagePaths;
        SnapshotDiffResult? snapshotDiff = null;

        if (request.SnapshotDiffMode == SnapshotDiffMode.None) {
            exportedMarkdownPaths = MarkdownExporter.Export(
                analysisResult,
                outputDirectory,
                options);

            exportedReviewPackagePaths = ReviewPackageExporter.Export(
                analysisResult,
                outputDirectory,
                options);
        } else {
            if (baselineSnapshot is null) {
                if (request.RequireBaselineSnapshot) {
                    throw new InvalidOperationException(
                        "前回スナップショットが見つかりません。初回は通常出力を実行するか、基準スナップショットを指定してください。");
                }
            } else {
                SnapshotCompatibilityValidator.Validate(
                    baselineSnapshot,
                    currentSnapshot);
            }

            snapshotDiff = CodeAtlasSnapshotComparer.Compare(
                baselineSnapshot,
                currentSnapshot);

            exportedMarkdownPaths = SnapshotDiffReviewExporter.Export(
                analysisResult,
                snapshotDiff,
                outputDirectory,
                options);

            exportedReviewPackagePaths = Array.Empty<string>();
        }

        var stagedSnapshotPath = await CodeAtlasSnapshotStore.StageHistoryAsync(
            currentSnapshot,
            outputDirectory,
            cancellationToken);

        return new AnalysisOutputPreparation {
            ExportedMarkdownPaths = exportedMarkdownPaths,
            ExportedReviewPackagePaths = exportedReviewPackagePaths,
            ExportedMetadataPaths = [stagedSnapshotPath],
            StagedSnapshotPath = stagedSnapshotPath,
            SnapshotDiff = snapshotDiff
        };
    }

    public Task<string> CommitSnapshotAsync(
        AnalysisOutputPreparation preparation,
        string outputDirectory,
        CancellationToken cancellationToken = default) {
        return CodeAtlasSnapshotStore.PromoteToLatestAsync(
            preparation.StagedSnapshotPath,
            outputDirectory,
            cancellationToken);
    }

    private static Task<CodeAtlasSnapshot?> LoadBaselineAsync(
        AnalyzerRunRequest request,
        string outputDirectory,
        CancellationToken cancellationToken) {
        return request.SnapshotDiffMode switch {
            SnapshotDiffMode.AgainstPreviousOutput =>
                CodeAtlasSnapshotStore.TryLoadLatestAsync(
                    outputDirectory,
                    cancellationToken),

            SnapshotDiffMode.AgainstSpecifiedSnapshot =>
                CodeAtlasSnapshotStore.TryLoadAsync(
                    request.BaselineSnapshotPath,
                    cancellationToken),

            SnapshotDiffMode.None =>
                Task.FromResult<CodeAtlasSnapshot?>(null),

            _ => throw new InvalidOperationException(
                $"未対応のスナップショット差分モードです: {request.SnapshotDiffMode}")
        };
    }
}
