using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis;
using CodeAtlas.Core.Models;
using Microsoft.CodeAnalysis.MSBuild;

namespace CodeAtlas.Core.Services;

internal sealed class SolutionAnalysisService {
    public async Task<SolutionAnalysisResult> AnalyzeAsync(
        string solutionPath,
        AnalyzerOptions options,
        IAnalysisLogger? logger,
        IAnalysisProgress? progress,
        CancellationToken cancellationToken) {
        progress?.Report("MSBuild を初期化しています...", 5);
        MsBuildRegistration.RegisterOrThrow(logger);

        using var workspace = MSBuildWorkspace.Create();
        workspace.RegisterWorkspaceFailedHandler(eventArgs =>
            logger?.Warn(
                $"[Workspace] {eventArgs.Diagnostic.Kind}: " +
                eventArgs.Diagnostic.Message));

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("ソリューションを読み込んでいます...", 15);

        var solution = await workspace.OpenSolutionAsync(
            solutionPath,
            cancellationToken: cancellationToken);
        var analyzer = new RoslynCodeAtlas(
            solution,
            solutionPath,
            options);

        logger?.Info("Analyzing...");
        progress?.Report("解析を開始しています...", 25);

        return await analyzer.AnalyzeAsync(
            progress,
            cancellationToken);
    }
}
