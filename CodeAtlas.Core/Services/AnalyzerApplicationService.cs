using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis.MSBuild;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using System.Text.RegularExpressions;

namespace CodeAtlas.Core.Services;

public sealed class AnalyzerApplicationService {
    public async Task<AnalyzerRunResult> RunAsync(
        AnalyzerRunRequest request,
        IAnalysisLogger? logger = null,
        IAnalysisProgress? progress = null,
        CancellationToken cancellationToken = default) {
        Validate(request);

        var solutionPath = Path.GetFullPath(request.SolutionPath);
        var outputDirectory = Path.GetFullPath(request.OutputDirectory);

        Directory.CreateDirectory(outputDirectory);

        var markdownDirectory = OutputLayout.GetMarkdownDirectory(outputDirectory);
        var reviewPackagesDirectory = OutputLayout.GetReviewPackagesDirectory(outputDirectory);
        var archivesDirectory = OutputLayout.GetArchivesDirectory(outputDirectory);

        Directory.CreateDirectory(markdownDirectory);
        Directory.CreateDirectory(reviewPackagesDirectory);
        Directory.CreateDirectory(archivesDirectory);

        logger?.Info($"Solution : {solutionPath}");
        logger?.Info($"Output   : {outputDirectory}");
        progress?.Report("MSBuild を初期化しています...", 5);

        RegisterMsBuildOrThrow(logger);

        var options = AnalyzerOptions.CreateDefault(solutionPath);
        options.UseGitIgnore = request.UseGitIgnore;
        options.MaskSecrets = request.MaskSecrets;
        options.MaxCharsPerChunk = request.MaxCharsPerChunk;
        options.AdditionalReviewRequirements = request.AdditionalReviewRequirements;

        if (!string.IsNullOrWhiteSpace(request.AdditionalReviewRequirements)) {
            logger?.Info("追加レビュー要件が指定されています。");
        }

        using var workspace = MSBuildWorkspace.Create();
        workspace.WorkspaceFailed += (_, e) =>
        {
            logger?.Warn($"[Workspace] {e.Diagnostic.Kind}: {e.Diagnostic.Message}");
        };

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report("ソリューションを読み込んでいます...", 15);
        var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

        var analyzer = new RoslynCodeAtlas(solution, solutionPath, options);

        logger?.Info("Analyzing...");
        progress?.Report("解析を開始しています...", 25);

        var result = await analyzer.AnalyzeAsync(progress, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        logger?.Info("Exporting markdown...");
        progress?.Report("Markdown を出力しています...", 90);
        var exportedMarkdownPaths = MarkdownExporter.Export(result, outputDirectory, options);

        logger?.Info("Exporting review packages...");
        progress?.Report("AIレビュー用パッケージを出力しています...", 95);
        var exportedReviewPackagePaths = ReviewPackageExporter.Export(result, outputDirectory, options);

        var filesToArchive = exportedMarkdownPaths
            .Concat(exportedReviewPackagePaths)
            .ToArray();

        logger?.Info("Exporting zip...");
        progress?.Report("ZIP を出力しています...", 98);
        var zipArchivePath = ZipArchiveExporter.Export(
            solutionPath,
            outputDirectory,
            request.ZipOutputMode,
            filesToArchive);

        var outputFileCount = filesToArchive.Length;

        progress?.Report("完了", 100);
        logger?.Info("Done.");

        return new AnalyzerRunResult {
            SolutionPath = solutionPath,
            OutputDirectory = outputDirectory,
            MarkdownDirectory = markdownDirectory,
            ReviewPackagesDirectory = reviewPackagesDirectory,
            ArchivesDirectory = archivesDirectory,
            ProjectCount = result.Projects.Count,
            OutputFileCount = outputFileCount,
            ZipArchivePath = zipArchivePath,
            ExportedMarkdownPaths = exportedMarkdownPaths,
            ExportedReviewPackagePaths = exportedReviewPackagePaths
        };
    }

    private static void Validate(AnalyzerRunRequest request) {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.SolutionPath)) {
            throw new InvalidOperationException("ソリューションファイルを指定してください。");
        }

        if (!File.Exists(request.SolutionPath)) {
            throw new FileNotFoundException("ソリューションファイルが見つかりません。", request.SolutionPath);
        }

        if (string.IsNullOrWhiteSpace(request.OutputDirectory)) {
            throw new InvalidOperationException("出力先フォルダを指定してください。");
        }

        if (request.MaxCharsPerChunk <= 0) {
            throw new InvalidOperationException("最大チャンク文字数は 1 以上で指定してください。");
        }
    }

    private static void RegisterMsBuildOrThrow(IAnalysisLogger? logger) {
        if (MSBuildLocator.IsRegistered) {
            return;
        }

        var instances = MSBuildLocator.QueryVisualStudioInstances().ToList();
        if (instances.Count > 0) {
            var instance = instances                .OrderByDescending(x => x.Version)                .First();

            logger?.Info($"MSBuild: {instance.MSBuildPath}");
            MSBuildLocator.RegisterInstance(instance);
            return;
        }

        var sdkPath = FindDotNetSdkMsBuildPath();
        if (sdkPath is not null) {
            logger?.Info($"MSBuild: {sdkPath}");
            MSBuildLocator.RegisterMSBuildPath(sdkPath);
            return;
        }

        throw new InvalidOperationException(            "MSBuild を検出できませんでした。Visual Studio / Build Tools / .NET SDK の状態を確認してください。");
    }

    private static string? FindDotNetSdkMsBuildPath() {
        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrWhiteSpace(dotnetRoot)) {
            var candidate = FindLatestSdkPath(dotnetRoot);
            if (candidate is not null) {
                return candidate;
            }
        }

        var candidates = new[]
        {
            @"C:\Program Files\dotnet",
            @"C:\Program Files (x86)\dotnet"
        };

        foreach (var root in candidates) {
            var candidate = FindLatestSdkPath(root);
            if (candidate is not null) {
                return candidate;
            }
        }

        return null;
    }

    private static string? FindLatestSdkPath(string dotnetRoot) {
        var sdkRoot = Path.Combine(dotnetRoot, "sdk");
        if (!Directory.Exists(sdkRoot)) {
            return null;
        }

        var dirs = Directory.GetDirectories(sdkRoot)
            .OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var dir in dirs) {
            var msbuildDll = Path.Combine(dir, "MSBuild.dll");
            if (File.Exists(msbuildDll)) {
                return dir;
            }
        }

        return null;
    }

    private static IReadOnlyList<string> CollectCurrentRunMarkdownFiles(string outputDirectory) {
        if (!Directory.Exists(outputDirectory)) {
            return Array.Empty<string>();
        }

        var markdownFiles = Directory.GetFiles(outputDirectory, "*.md", SearchOption.TopDirectoryOnly);

        var currentRunPatterns = new[]
        {
        new Regex(@"^\d{2}_.+\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"^\d{2}_.+\.namespace\.graph\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"^\d{2}_.+\.class\.graph\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"^10_ArchitectureReview\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"^11_HighRiskChunks\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"^12_TopFilesReview\.md$", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    };

        return markdownFiles
            .Where(path => {
                var fileName = Path.GetFileName(path);
                return currentRunPatterns.Any(pattern => pattern.IsMatch(fileName));
            })
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}