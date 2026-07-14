using CodeAtlas.Core.Abstractions;
using Microsoft.Build.Locator;

namespace CodeAtlas.Core.Services;

internal static class MsBuildRegistration {
    private static readonly string[] DotNetRoots = [
        @"C:\Program Files\dotnet",
        @"C:\Program Files (x86)\dotnet"
    ];

    public static void RegisterOrThrow(IAnalysisLogger? logger) {
        if (MSBuildLocator.IsRegistered) {
            return;
        }

        var visualStudioInstance = MSBuildLocator
            .QueryVisualStudioInstances()
            .OrderByDescending(instance => instance.Version)
            .FirstOrDefault();

        if (visualStudioInstance is not null) {
            logger?.Info($"MSBuild: {visualStudioInstance.MSBuildPath}");
            MSBuildLocator.RegisterInstance(visualStudioInstance);
            return;
        }

        var sdkPath = FindDotNetSdkMsBuildPath();
        if (sdkPath is not null) {
            logger?.Info($"MSBuild: {sdkPath}");
            MSBuildLocator.RegisterMSBuildPath(sdkPath);
            return;
        }

        throw new InvalidOperationException(
            "MSBuild を検出できませんでした。Visual Studio / Build Tools / .NET SDK の状態を確認してください。");
    }

    private static string? FindDotNetSdkMsBuildPath() {
        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrWhiteSpace(dotnetRoot)) {
            var sdkPath = FindLatestSdkPath(dotnetRoot);
            if (sdkPath is not null) {
                return sdkPath;
            }
        }

        return DotNetRoots
            .Select(FindLatestSdkPath)
            .FirstOrDefault(path => path is not null);
    }

    private static string? FindLatestSdkPath(string dotnetRoot) {
        var sdkRoot = Path.Combine(dotnetRoot, "sdk");
        if (!Directory.Exists(sdkRoot)) {
            return null;
        }

        return Directory.GetDirectories(sdkRoot)
            .OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(directory =>
                File.Exists(Path.Combine(directory, "MSBuild.dll")));
    }
}
