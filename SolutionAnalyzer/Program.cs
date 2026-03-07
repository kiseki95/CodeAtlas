using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis.MSBuild;
using SolutionAnalyzer;
using SolutionAnalyzer.Analysis;
using SolutionAnalyzer.Export;

if (args.Length == 0) {
    Console.Error.WriteLine("使い方: SolutionAnalyzer <solution-file> [output-dir]");
    return 1;
}

var solutionPath = Path.GetFullPath(args[0]);
if (!File.Exists(solutionPath)) {
    Console.Error.WriteLine($"ソリューションファイルが見つからない: {solutionPath}");
    return 1;
}

var outputDir = args.Length >= 2
    ? Path.GetFullPath(args[1])
    : Path.Combine(Directory.GetCurrentDirectory(), "_llm_dump");

Directory.CreateDirectory(outputDir);

RegisterMsBuildOrThrow();

using var workspace = MSBuildWorkspace.Create();
workspace.WorkspaceFailed += (_, e) => {
    Console.Error.WriteLine($"[Workspace] {e.Diagnostic.Kind}: {e.Diagnostic.Message}");
};

Console.WriteLine($"Solution : {solutionPath}");
Console.WriteLine($"Output   : {outputDir}");

var options = AnalyzerOptionsEx.CreateDefault(solutionPath);
var solution = await workspace.OpenSolutionAsync(solutionPath);

var analyzer = new RoslynSolutionAnalyzer(solution, solutionPath, options);
var result = await analyzer.AnalyzeAsync();

MarkdownExporter.Export(result, outputDir, options);

Console.WriteLine("Done.");
return 0;

static void RegisterMsBuildOrThrow() {
    if (MSBuildLocator.IsRegistered) {
        return;
    }

    // 1. 自動検出
    var instances = MSBuildLocator.QueryVisualStudioInstances().ToList();
    if (instances.Count > 0) {
        // 一番新しいものを使う
        var instance = instances
            .OrderByDescending(x => x.Version)
            .First();

        Console.WriteLine($"MSBuild: {instance.MSBuildPath}");
        MSBuildLocator.RegisterInstance(instance);
        return;
    }

    // 2. dotnet SDK の MSBuild を手動登録
    var sdkPath = FindDotNetSdkMsBuildPath();
    if (sdkPath is not null) {
        Console.WriteLine($"MSBuild: {sdkPath}");
        MSBuildLocator.RegisterMSBuildPath(sdkPath);
        return;
    }

    throw new InvalidOperationException(
        "MSBuild を検出できなかった。Visual Studio / Build Tools / .NET SDK のインストール状態を確認しなさい。");
}

static string? FindDotNetSdkMsBuildPath() {
    // DOTNET_ROOT を最優先
    var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
    if (!string.IsNullOrWhiteSpace(dotnetRoot)) {
        var candidate = FindLatestSdkPath(dotnetRoot);
        if (candidate is not null) {
            return candidate;
        }
    }

    // Windows の標準的な配置先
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

static string? FindLatestSdkPath(string dotnetRoot) {
    var sdkRoot = Path.Combine(dotnetRoot, "sdk");
    if (!Directory.Exists(sdkRoot)) {
        return null;
    }

    var dirs = Directory.GetDirectories(sdkRoot)
        .OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
        .ToList();

    foreach (var dir in dirs) {
        // MSBuildLocator.RegisterMSBuildPath には MSBuild.dll があるディレクトリを渡す
        var msbuildDll = Path.Combine(dir, "MSBuild.dll");
        if (File.Exists(msbuildDll)) {
            return dir;
        }
    }

    return null;
}