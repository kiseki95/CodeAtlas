using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;
using Microsoft.Build.Locator;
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
        Validate(request);

        var solutionPath =
            Path.GetFullPath(request.SolutionPath);

        var outputDirectory =
            Path.GetFullPath(request.OutputDirectory);

        Directory.CreateDirectory(outputDirectory);

        var markdownDirectory =
            OutputLayout.GetMarkdownDirectory(
                outputDirectory);

        var reviewPackagesDirectory =
            OutputLayout.GetReviewPackagesDirectory(
                outputDirectory);

        var archivesDirectory =
            OutputLayout.GetArchivesDirectory(
                outputDirectory);

        var metadataDirectory =
            OutputLayout.GetMetadataDirectory(
                outputDirectory);

        var diffReviewDirectory =
            OutputLayout.GetDiffReviewDirectory(
                outputDirectory);

        var compressedOutputDirectory =
            OutputLayout.GetCompressedDirectory(
                outputDirectory);

        Directory.CreateDirectory(markdownDirectory);
        Directory.CreateDirectory(reviewPackagesDirectory);
        Directory.CreateDirectory(archivesDirectory);
        Directory.CreateDirectory(metadataDirectory);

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

        RegisterMsBuildOrThrow(logger);

        var options = AnalyzerOptionsFactory.Create(
            request,
            solutionPath);

        if (!string.IsNullOrWhiteSpace(
                request.AdditionalReviewRequirements)) {
            logger?.Info(
                "追加レビュー要件が指定されています。");
        }

        using var workspace = MSBuildWorkspace.Create();

        workspace.WorkspaceFailed += (_, e) => {
            logger?.Warn(
                $"[Workspace] {e.Diagnostic.Kind}: {e.Diagnostic.Message}");
        };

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
            compressedOutputDirectory);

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
            MarkdownDirectory = markdownDirectory,
            ReviewPackagesDirectory =
                reviewPackagesDirectory,
            ArchivesDirectory = archivesDirectory,
            MetadataDirectory = metadataDirectory,
            DiffReviewDirectory = diffReviewDirectory,
            CompressedOutputDirectory =
                compressedOutputDirectory,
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

    private static void Validate(
        AnalyzerRunRequest request) {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(
                request.SolutionPath)) {
            throw new InvalidOperationException(
                "ソリューションファイルを指定してください。");
        }

        if (!File.Exists(request.SolutionPath)) {
            throw new FileNotFoundException(
                "ソリューションファイルが見つかりません。",
                request.SolutionPath);
        }

        if (string.IsNullOrWhiteSpace(
                request.OutputDirectory)) {
            throw new InvalidOperationException(
                "出力先フォルダを指定してください。");
        }

        if (request.ProjectExportScope ==
                ProjectExportScope.SelectedProjects &&
            request.SelectedProjectPaths.Count == 0) {
            throw new InvalidOperationException(
                "選択プロジェクト出力では、対象プロジェクトを1つ以上指定してください。");
        }

        if (request.MaxCharsPerChunk <= 0) {
            throw new InvalidOperationException(
                "最大チャンク文字数は 1 以上で指定してください。");
        }

        if (request.SnapshotDiffMode ==
                SnapshotDiffMode.AgainstSpecifiedSnapshot &&
            string.IsNullOrWhiteSpace(
                request.BaselineSnapshotPath)) {
            throw new InvalidOperationException(
                "基準スナップショットファイルを指定してください。");
        }

        if (request.SnapshotDiffMode ==
                SnapshotDiffMode.AgainstSpecifiedSnapshot &&
            !File.Exists(
                request.BaselineSnapshotPath)) {
            throw new FileNotFoundException(
                "基準スナップショットファイルが見つかりません。",
                request.BaselineSnapshotPath);
        }

        if (request.CompressionMinimumOccurrenceCount < 2) {
            throw new InvalidOperationException(
                "圧縮候補の最小出現回数は 2 以上で指定してください。");
        }

        if (request.CompressionMinimumEntryTokenSavings < 1) {
            throw new InvalidOperationException(
                "辞書エントリ単位の最小削減トークン数は 1 以上で指定してください。");
        }

        if (request.CompressionMinimumTotalTokenSavings < 0) {
            throw new InvalidOperationException(
                "全体の最小削減トークン数は 0 以上で指定してください。");
        }

        if (request.CompressionMinimumSavingsRatio
                is < 0 or > 1) {
            throw new InvalidOperationException(
                "最小圧縮率は 0 以上 1 以下で指定してください。");
        }
    }

    private static void RegisterMsBuildOrThrow(
        IAnalysisLogger? logger) {
        if (MSBuildLocator.IsRegistered) {
            return;
        }

        var instances =
            MSBuildLocator
                .QueryVisualStudioInstances()
                .ToList();

        if (instances.Count > 0) {
            var instance = instances
                .OrderByDescending(x => x.Version)
                .First();

            logger?.Info(
                $"MSBuild: {instance.MSBuildPath}");

            MSBuildLocator.RegisterInstance(instance);
            return;
        }

        var sdkPath =
            FindDotNetSdkMsBuildPath();

        if (sdkPath is not null) {
            logger?.Info(
                $"MSBuild: {sdkPath}");

            MSBuildLocator.RegisterMSBuildPath(
                sdkPath);

            return;
        }

        throw new InvalidOperationException(
            "MSBuild を検出できませんでした。Visual Studio / Build Tools / .NET SDK の状態を確認してください。");
    }

    private static string? FindDotNetSdkMsBuildPath() {
        var dotnetRoot =
            Environment.GetEnvironmentVariable(
                "DOTNET_ROOT");

        if (!string.IsNullOrWhiteSpace(dotnetRoot)) {
            var candidate =
                FindLatestSdkPath(dotnetRoot);

            if (candidate is not null) {
                return candidate;
            }
        }

        var candidates = new[] {
            @"C:\Program Files\dotnet",
            @"C:\Program Files (x86)\dotnet"
        };

        foreach (var root in candidates) {
            var candidate =
                FindLatestSdkPath(root);

            if (candidate is not null) {
                return candidate;
            }
        }

        return null;
    }

    private static string? FindLatestSdkPath(
        string dotnetRoot) {
        var sdkRoot =
            Path.Combine(
                dotnetRoot,
                "sdk");

        if (!Directory.Exists(sdkRoot)) {
            return null;
        }

        var directories =
            Directory.GetDirectories(sdkRoot)
                .OrderByDescending(
                    Path.GetFileName,
                    StringComparer.OrdinalIgnoreCase);

        foreach (var directory in directories) {
            var msbuildDll =
                Path.Combine(
                    directory,
                    "MSBuild.dll");

            if (File.Exists(msbuildDll)) {
                return directory;
            }
        }

        return null;
    }
}
