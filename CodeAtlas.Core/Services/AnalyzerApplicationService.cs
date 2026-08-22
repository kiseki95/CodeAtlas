using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Services;

public sealed class AnalyzerApplicationService {
    private readonly SolutionAnalysisService _analysisService = new();
    private readonly AnalysisOutputCoordinator _outputCoordinator = new();
    private readonly OutputCompressionCoordinator _compressionCoordinator =
        new();

    public async Task<AnalyzerRunResult> RunAsync(AnalyzerRunRequest request, IAnalysisLogger? logger = null, IAnalysisProgress? progress = null, CancellationToken cancellationToken = default) {
        AnalyzerRunRequestValidator.Validate(request);

        var solutionPath = Path.GetFullPath(request.SolutionPath);
        var outputDirectory = Path.GetFullPath(request.OutputDirectory);
        using var outputDirectoryLease = await OutputDirectoryRunGate.EnterAsync(outputDirectory, cancellationToken);
        using var processRunLease = await AnalyzerProcessRunGate.EnterAsync(cancellationToken);
        var directories = AnalysisOutputDirectories.Create(outputDirectory);
        var options = AnalyzerOptionsFactory.Create(request);
        var cacheDirectory = FileAnalysisCache.GetDefaultDirectory(solutionPath);
        var analysisCache = new FileAnalysisCache(cacheDirectory, options.EnableAnalysisCache, logger, solutionPath);

        LogRunConfiguration(logger, request, solutionPath, directories.Root);

        var analysis = await _analysisService.AnalyzeAsync(solutionPath, options, analysisCache, logger, progress, cancellationToken);
        var cacheStatistics = analysisCache.Statistics;
        LogAnalysisCache(logger, analysisCache.IsEnabled, cacheStatistics);

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("出力内容を準備しています...", 88);

        var outputPreparation = await _outputCoordinator.PrepareAsync(request, analysis, options, directories.Root, cancellationToken);
        var projectCount = analysis.Projects.Count;
        analysis = null!;

        if (outputPreparation.SnapshotDiff is not null) {
            logger?.Info("Snapshot diff changed files: " + outputPreparation.SnapshotDiff.ChangedFiles.Count());
        }

        var generatedContentPaths = outputPreparation.ExportedMarkdownPaths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        progress?.Report(request.EnableTokenCompression ? "LLM 出力をトークン圧縮しています..." : "出力ファイルを確定しています...", 94);

        var compression = await _compressionCoordinator.CompressAsync(generatedContentPaths, directories.Root, request, cancellationToken);

        CompressionResultLogger.Log(logger, compression, directories.Compressed);

        if (compression.IsCompressed) {
            GeneratedFileCleaner.DeleteDirectory(directories.Markdown);
            GeneratedFileCleaner.DeleteDirectory(directories.DiffReview);
        }

        var filesToArchive = compression.ArchiveFilePaths
            .Concat(outputPreparation.ExportedMetadataPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        logger?.Info("Exporting zip...");
        progress?.Report("ZIP を出力しています...", 97);

        var zipArchivePath = ZipArchiveExporter.Export(solutionPath, directories.Root, request.ZipOutputMode, filesToArchive);

        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("スナップショットを確定しています...", 99);

        var latestSnapshotPath = await _outputCoordinator
            .CommitSnapshotAsync(outputPreparation, directories.Root, cancellationToken);
        var exportedMetadataPaths = outputPreparation
            .ExportedMetadataPaths
            .Append(latestSnapshotPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        progress?.Report("完了", 100);
        logger?.Info("Done.");

        return AnalyzerRunResultFactory.Create(solutionPath, directories, projectCount, outputPreparation, compression, exportedMetadataPaths, zipArchivePath, cacheStatistics);
    }

    private static void LogRunConfiguration(IAnalysisLogger? logger, AnalyzerRunRequest request, string solutionPath, string outputDirectory) {
        logger?.Info($"Solution : {solutionPath}");
        logger?.Info($"Output   : {outputDirectory}");
        logger?.Info(request.SnapshotDiffMode == SnapshotDiffMode.None ? "OutputMode: Full" : $"OutputMode: SnapshotDiff ({request.SnapshotDiffMode})");
        logger?.Info(request.EnableTokenCompression ? "TokenCompression: Enabled" : "TokenCompression: Disabled");
        logger?.Info($"TargetModel: {OpenAiTokenizationProfile.Resolve(request.TargetModel).ModelId}");
        logger?.Info($"OutputDetail: {request.OutputDetailMode}");
        logger?.Info(request.IncludeFormDesignerFiles ? "FormDesignerFiles: Included" : "FormDesignerFiles: Excluded");
        logger?.Info(request.EnableAnalysisCache ? "AnalysisCache: Enabled" : "AnalysisCache: Disabled");

        if (!string.IsNullOrWhiteSpace(request.AdditionalReviewRequirements)) {
            logger?.Info("追加レビュー要件が指定されています。");
        }
    }

    private static void LogAnalysisCache(IAnalysisLogger? logger, bool enabled, AnalysisCacheStatistics statistics) {
        if (enabled) {
            logger?.Info($"Analysis cache: {statistics.HitCount} reused, {statistics.MissCount} analyzed, {statistics.WriteCount} updated, {statistics.ErrorCount} error(s)");
        } else {
            logger?.Info($"Analysis cache disabled: {statistics.MissCount} file(s) analyzed");
        }
    }
}
