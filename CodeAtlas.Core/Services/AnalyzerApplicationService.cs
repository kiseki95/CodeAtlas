using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;
using Microsoft.CodeAnalysis.MSBuild;

namespace CodeAtlas.Core.Services;

public sealed class AnalyzerApplicationService {
    private readonly AnalysisOutputCoordinator _outputCoordinator =
        new();

    private readonly OutputCompressionCoordinator
        _compressionCoordinator = new();

    public async Task<AnalyzerRunResult> RunAsync(
        AnalyzerRunRequest request,
        IAnalysisLogger? logger = null,
        IAnalysisProgress? progress = null,
        CancellationToken cancellationToken = default) {
        AnalyzerRunRequestValidator.Validate(request);

        var solutionPath =
            Path.GetFullPath(request.SolutionPath);

        var directories = AnalysisOutputDirectories.Create(
            request.OutputDirectory);

        var outputDirectory = directories.Root;

        logger?.Info($"Solution : {solutionPath}");
        logger?.Info($"Output   : {outputDirectory}");

        logger?.Info(
            request.SnapshotDiffMode ==
                SnapshotDiffMode.None
                ? "OutputMode: Full"
                : $"OutputMode: SnapshotDiff ({request.SnapshotDiffMode})");

        logger?.Info(
            request.EnableTokenCompression
                ? "TokenCompression: Enabled"
                : "TokenCompression: Disabled");

        progress?.Report(
            "MSBuild を初期化しています...",
            5);

        MsBuildRegistration.RegisterOrThrow(logger);

        var options = AnalyzerOptionsFactory.Create(
            request,
            solutionPath);

        if (!string.IsNullOrWhiteSpace(
                request.AdditionalReviewRequirements)) {
            logger?.Info(
                "追加レビュー要件が指定されています。");
        }

        using var workspace = MSBuildWorkspace.Create();

        workspace.RegisterWorkspaceFailedHandler(e => {
            logger?.Warn(
                $"[Workspace] {e.Diagnostic.Kind}: {e.Diagnostic.Message}");
        });

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "ソリューションを読み込んでいます...",
            15);

        var solution =
            await workspace.OpenSolutionAsync(
                solutionPath,
                cancellationToken:
                    cancellationToken);

        var analyzer = new RoslynCodeAtlas(
            solution,
            solutionPath,
            options);

        logger?.Info("Analyzing...");

        progress?.Report(
            "解析を開始しています...",
            25);

        var result =
            await analyzer.AnalyzeAsync(
                progress,
                cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "出力内容を準備しています...",
            88);

        var outputPreparation =
            await _outputCoordinator.PrepareAsync(
                request,
                result,
                options,
                outputDirectory,
                cancellationToken);

        if (outputPreparation.SnapshotDiff is not null) {
            var changedCount =
                outputPreparation
                    .SnapshotDiff
                    .ChangedFiles
                    .Count();

            logger?.Info(
                $"Snapshot diff changed files: {changedCount}");
        }

        var generatedContentPaths =
            outputPreparation.ExportedMarkdownPaths
                .Concat(
                    outputPreparation
                        .ExportedReviewPackagePaths)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        progress?.Report(
            "LLM出力をトークン圧縮しています...",
            94);

        var compressionResult =
            await _compressionCoordinator.CompressAsync(
                generatedContentPaths,
                outputDirectory,
                request,
                cancellationToken);

        LogCompressionResult(
            logger,
            compressionResult,
            directories.Compressed);

        var filesToArchive =
            compressionResult.ArchiveFilePaths
                .Concat(
                    outputPreparation
                        .ExportedMetadataPaths)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        logger?.Info("Exporting zip...");

        progress?.Report(
            "ZIP を出力しています...",
            97);

        var zipArchivePath =
            ZipArchiveExporter.Export(
                solutionPath,
                outputDirectory,
                request.ZipOutputMode,
                filesToArchive);

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "スナップショットを確定しています...",
            99);

        var latestSnapshotPath =
            await _outputCoordinator
                .CommitSnapshotAsync(
                    outputPreparation,
                    outputDirectory,
                    cancellationToken);

        var exportedMetadataPaths =
            outputPreparation.ExportedMetadataPaths
                .Append(latestSnapshotPath)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var outputFileCount =
            compressionResult.ArchiveFilePaths.Count +
            exportedMetadataPaths.Length;

        progress?.Report("完了", 100);
        logger?.Info("Done.");

        return new AnalyzerRunResult {
            SolutionPath = solutionPath,
            OutputDirectory = outputDirectory,
            MarkdownDirectory = directories.Markdown,
            ReviewPackagesDirectory =
                directories.ReviewPackages,
            ArchivesDirectory = directories.Archives,
            MetadataDirectory = directories.Metadata,
            DiffReviewDirectory = directories.DiffReview,
            CompressedOutputDirectory =
                directories.Compressed,
            ProjectCount = result.Projects.Count,
            OutputFileCount = outputFileCount,
            ZipArchivePath = zipArchivePath,
            ExportedMarkdownPaths =
                outputPreparation
                    .ExportedMarkdownPaths,
            ExportedReviewPackagePaths =
                outputPreparation
                    .ExportedReviewPackagePaths,
            ExportedMetadataPaths =
                exportedMetadataPaths,
            ExportedCompressedPaths =
                compressionResult
                    .GeneratedArtifactPaths,
            IsTokenCompressed =
                compressionResult.IsCompressed,
            CompressionOriginalTokenCount =
                compressionResult
                    .OriginalTokenCount,
            CompressionCompressedTokenCount =
                compressionResult
                    .CompressedTokenCount,
            CompressionSavedTokenCount =
                compressionResult
                    .SavedTokenCount,
            CompressionSavingsRatio =
                compressionResult
                    .SavingsRatio
        };
    }

    private static void LogCompressionResult(
        IAnalysisLogger? logger,
        OutputCompressionResult result,
        string compressedOutputDirectory) {
        if (!string.IsNullOrWhiteSpace(
                result.FailureReason)) {
            logger?.Warn(
                "トークン圧縮に失敗したため、通常出力を使用します。");

            logger?.Warn(result.FailureReason);

            if (result.OriginalTokenCount > 0) {
                LogCompressionAnalysis(
                    logger,
                    result);
            }

            return;
        }

        if (!result.IsEnabled) {
            return;
        }

        if (!result.IsCompressed) {
            logger?.Info(
                "トークン圧縮は有効ですが、圧縮条件を満たさなかったため通常出力を使用します。");

            LogCompressionAnalysis(
                logger,
                result);

            return;
        }

        logger?.Info(
            "Token compression completed.");

        LogCompressionAnalysis(
            logger,
            result);

        logger?.Info(
            $"Compressed output: {compressedOutputDirectory}");
    }

    private static void LogCompressionAnalysis(
        IAnalysisLogger? logger,
        OutputCompressionResult result) {
        logger?.Info(
            $"Compression analysis: " +
            $"files={result.SourceFileCount}, " +
            $"blocks={result.CSharpBlockCount}, " +
            $"candidates={result.CandidateCount}, " +
            $"diagnostics={result.DiagnosticCount}, " +
            $"proposedDictionary={result.DictionaryEntryCount}");

        logger?.Info(
            $"Compression estimate: " +
            $"original={result.OriginalTokenCount}, " +
            $"compressed={result.CompressedTokenCount}, " +
            $"dictionary={result.DictionaryTokenCount}, " +
            $"saved={result.SavedTokenCount}, " +
            $"ratio={result.SavingsRatio:P2}");
    }

}
