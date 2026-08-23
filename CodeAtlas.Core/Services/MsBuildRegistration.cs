using CodeAtlas.Core.Abstractions;
using Microsoft.Build.Locator;

namespace CodeAtlas.Core.Services;

internal static class MsBuildRegistration {
    private static readonly object RegistrationLock = new();
    private static readonly string[] DotNetRoots = [
        @"C:\Program Files\dotnet",
        @"C:\Program Files (x86)\dotnet"
    ];

    private static readonly string[] VisualStudioRoots = [
        @"C:\Program Files\Microsoft Visual Studio",
        @"C:\Program Files (x86)\Microsoft Visual Studio"
    ];

    public static void RegisterOrThrow(IAnalysisLogger? logger) {
        if (MSBuildLocator.IsRegistered) {
            return;
        }

        lock (RegistrationLock) {
            if (!MSBuildLocator.IsRegistered) {
                RegisterCore(logger);
            }
        }
    }

    private static void RegisterCore(IAnalysisLogger? logger) {
        var visualStudioMsBuildPath = FindVisualStudioMsBuildPath();
        if (visualStudioMsBuildPath is not null) {
            logger?.Info($"MSBuild: {visualStudioMsBuildPath}");
            MSBuildLocator.RegisterMSBuildPath(visualStudioMsBuildPath);
            return;
        }

        var sdkPath = FindDotNetSdkMsBuildPath();
        if (sdkPath is not null) {
            logger?.Info($"MSBuild: {sdkPath}");
            MSBuildLocator.RegisterMSBuildPath(sdkPath);
            return;
        }

        var visualStudioInstance = FindVisualStudioInstance(logger);
        if (visualStudioInstance is not null) {
            logger?.Info($"MSBuild: {visualStudioInstance.MSBuildPath}");
            MSBuildLocator.RegisterInstance(visualStudioInstance);
            return;
        }

        throw new InvalidOperationException("MSBuild を検出できませんでした。Visual Studio / Build Tools / .NET SDK の状態を確認してください。");
    }

    private static VisualStudioInstance? FindVisualStudioInstance(IAnalysisLogger? logger) {
        try {
            return MSBuildLocator.QueryVisualStudioInstances().Where(instance => instance.DiscoveryType != DiscoveryType.DotNetSdk).OrderByDescending(instance => instance.Version).FirstOrDefault();
        } catch (DllNotFoundException exception) {
            logger?.Warn($"MSBuild Locator の自動探索を利用できませんでした。直接探索へ切り替えます: {exception.Message}");
            return null;
        }
    }

    private static string? FindVisualStudioMsBuildPath() {
        return VisualStudioRoots
            .Where(Directory.Exists)
            .SelectMany(root => Directory.EnumerateDirectories(root)
                .SelectMany(versionDirectory => Directory.EnumerateDirectories(versionDirectory)
                    .Select(editionDirectory => Path.Combine(editionDirectory, "MSBuild", "Current", "Bin"))))
            .Where(directory => File.Exists(Path.Combine(directory, "MSBuild.exe")) && File.Exists(Path.Combine(directory, "Microsoft.Build.dll")))
            .OrderByDescending(GetVisualStudioVersion)
            .ThenByDescending(path => path, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static Version GetVisualStudioVersion(string msBuildPath) {
        var editionDirectory = Directory.GetParent(Directory.GetParent(Directory.GetParent(msBuildPath)!.FullName)!.FullName);
        return Version.TryParse(editionDirectory?.Parent?.Name, out var version) ? version : new Version();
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

    internal static string? FindLatestSdkPath(string dotnetRoot) {
        var sdkRoot = Path.Combine(dotnetRoot, "sdk");
        if (!Directory.Exists(sdkRoot)) {
            return null;
        }

        return Directory.GetDirectories(sdkRoot)
            .OrderByDescending(GetSdkVersion)
            .ThenByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(directory => File.Exists(Path.Combine(directory, "MSBuild.dll")));
    }

    private static Version GetSdkVersion(string sdkPath) {
        var versionText = Path.GetFileName(sdkPath).Split('-', 2)[0];
        return Version.TryParse(versionText, out var version) ? version : new Version();
    }
}
