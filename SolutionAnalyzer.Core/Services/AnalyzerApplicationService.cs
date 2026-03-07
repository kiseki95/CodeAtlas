using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis.MSBuild;
using SolutionAnalyzer.Analysis;
using SolutionAnalyzer.Core.Abstractions;
using SolutionAnalyzer.Core.Models;
using SolutionAnalyzer.Export;

namespace SolutionAnalyzer.Core.Services;

public sealed class AnalyzerApplicationService {
    public async Task<AnalyzerRunResult> RunAsync(AnalyzerRunRequest request, IAnalysisLogger? logger = null, CancellationToken cancellationToken = default) {
        Validate(request);

        var solutionPath = Path.GetFullPath(request.SolutionPath);
        var outputDirectory = Path.GetFullPath(request.OutputDirectory);

        Directory.CreateDirectory(outputDirectory);

        logger?.Info($"Solution : {solutionPath}");
        logger?.Info($"Output   : {outputDirectory}");

        RegisterMsBuildOrThrow(logger);

        var options = AnalyzerOptionsEx.CreateDefault(solutionPath);
        options.UseGitIgnore = request.UseGitIgnore;
        options.MaskSecrets = request.MaskSecrets;
        options.MaxCharsPerChunk = request.MaxCharsPerChunk;
        options.AdditionalReviewRequirements =
            ReviewRequirementsLoader.Load(request.ReviewRequirementsFilePath);

        if (!string.IsNullOrWhiteSpace(request.ReviewRequirementsFilePath)) {
            logger?.Info($"Review Requirements : {Path.GetFullPath(request.ReviewRequirementsFilePath)}");
        }

        using var workspace = MSBuildWorkspace.Create();
        workspace.WorkspaceFailed += (_, e) => {
            logger?.Warn($"[Workspace] {e.Diagnostic.Kind}: {e.Diagnostic.Message}");
        };

        cancellationToken.ThrowIfCancellationRequested();

        var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);
        var analyzer = new RoslynSolutionAnalyzer(solution, solutionPath, options);

        logger?.Info("Analyzing...");
        var result = await analyzer.AnalyzeAsync();

        cancellationToken.ThrowIfCancellationRequested();

        logger?.Info("Exporting markdown...");
        MarkdownExporter.Export(result, outputDirectory, options);

        var outputFileCount = Directory.Exists(outputDirectory)
            ? Directory.GetFiles(outputDirectory, "*.md", SearchOption.TopDirectoryOnly).Length
            : 0;

        logger?.Info("Done.");

        return new AnalyzerRunResult {
            SolutionPath = solutionPath,
            OutputDirectory = outputDirectory,
            ProjectCount = result.Projects.Count,
            OutputFileCount = outputFileCount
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
            var instance = instances.OrderByDescending(x => x.Version).First();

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

        throw new InvalidOperationException("MSBuild を検出できませんでした。Visual Studio / Build Tools / .NET SDK の状態を確認してください。");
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
}