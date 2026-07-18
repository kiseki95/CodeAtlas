using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Services;

public sealed class AnalyzerApplicationService {
    private readonly SolutionAnalysisService _analysisService = new();
    private readonly AnalysisOutputCoordinator _outputCoordinator = new();
    private readonly OutputCompressionCoordinator _compressionCoordinator =
        new();

    public async Task<AnalyzerRunResult> RunAsync(
        AnalyzerRunRequest request,
        IAnalysisLogger? logger = null,
        IAnalysisProgress? progress = null,
        CancellationToken cancellationToken = default) {
        AnalyzerRunRequestValidator.Validate(request);

        var solutionPath = Path.GetFullPath(request.SolutionPath);
        var directories = AnalysisOutputDirectories.Create(
            request.OutputDirectory);
        var options = AnalyzerOptionsFactory.Create(request);

        LogRunConfiguration(
            logger,
            request,
            solutionPath,
            directories.Root);

        var analysis = await _analysisService.AnalyzeAsync(
            solutionPath,
            options,
            logger,
            progress,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("出力内容を準備しています...", 88);

        var outputPreparation = await _outputCoordinator.PrepareAsync(
            request,
            analysis,
            options,
            directories.Root,
            cancellationToken);

        if (outputPreparation.SnapshotDiff is not null) {
            logger?.Info(
                "Snapshot diff changed files: " +
                outputPreparation.SnapshotDiff.ChangedFiles.Count());
        }

        var generatedContentPaths = outputPreparation
            .ExportedMarkdownPaths
            .Concat(outputPreparation.ExportedReviewPackagePaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        progress?.Report(
            "LLM 出力をトークン圧縮しています...",
            94);

        var compression = await _compressionCoordinator.CompressAsync(
            generatedContentPaths,
            directories.Root,
            request,
            cancellationToken);

        CompressionResultLogger.Log(
            logger,
            compression,
            directories.Compressed);

        var filesToArchive = compression.ArchiveFilePaths
            .Concat(outputPreparation.ExportedMetadataPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        logger?.Info("Exporting zip...");
        progress?.Report("ZIP を出力しています...", 97);

        var zipArchivePath = ZipArchiveExporter.Export(
            solutionPath,
            directories.Root,
            request.ZipOutputMode,
            filesToArchive);

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(
            "スナップショットを確定しています...",
            99);

        var latestSnapshotPath = await _outputCoordinator
            .CommitSnapshotAsync(
                outputPreparation,
                directories.Root,
                cancellationToken);
        var exportedMetadataPaths = outputPreparation
            .ExportedMetadataPaths
            .Append(latestSnapshotPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        progress?.Report("完了", 100);
        logger?.Info("Done.");

        return AnalyzerRunResultFactory.Create(
            solutionPath,
            directories,
            analysis,
            outputPreparation,
            compression,
            exportedMetadataPaths,
            zipArchivePath);
    }

    private static void LogRunConfiguration(
        IAnalysisLogger? logger,
        AnalyzerRunRequest request,
        string solutionPath,
        string outputDirectory) {
        logger?.Info($"Solution : {solutionPath}");
        logger?.Info($"Output   : {outputDirectory}");
        logger?.Info(request.SnapshotDiffMode == SnapshotDiffMode.None
            ? "OutputMode: Full"
            : $"OutputMode: SnapshotDiff ({request.SnapshotDiffMode})");
        logger?.Info(request.EnableTokenCompression
            ? "TokenCompression: Enabled"
            : "TokenCompression: Disabled");

        if (!string.IsNullOrWhiteSpace(
                request.AdditionalReviewRequirements)) {
            logger?.Info("追加レビュー要件が指定されています。");
        }
    }
}
