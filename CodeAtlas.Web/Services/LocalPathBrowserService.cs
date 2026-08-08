using CodeAtlas.Web.Models;
using CodeAtlas.Core;

namespace CodeAtlas.Web.Services;

public sealed class LocalPathBrowserService {
    public LocalPathListing Browse(string? path, bool includeSolutions) {
        if (string.IsNullOrWhiteSpace(path)) {
            var drives = DriveInfo.GetDrives()
                .Where(drive => drive.IsReady)
                .Select(drive => new LocalPathEntry(drive.Name, drive.RootDirectory.FullName, true, false))
                .ToArray();
            return new LocalPathListing("", null, drives);
        }

        var fullPath = Path.GetFullPath(path);
        if (!Directory.Exists(fullPath)) {
            throw new DirectoryNotFoundException($"フォルダーが見つかりません: {fullPath}");
        }

        var directories = Directory.EnumerateDirectories(fullPath)
            .Select(directory => new LocalPathEntry(Path.GetFileName(directory), directory, true, false));
        var solutions = includeSolutions
            ? Directory.EnumerateFiles(fullPath)
                .Where(SolutionFileSupport.IsSupported)
                .Select(file => new LocalPathEntry(Path.GetFileName(file), file, false, true))
            : Enumerable.Empty<LocalPathEntry>();

        var root = Path.GetPathRoot(fullPath);
        var parent = string.Equals(root, fullPath, StringComparison.OrdinalIgnoreCase)
            ? ""
            : Directory.GetParent(fullPath)?.FullName;

        return new LocalPathListing(
            fullPath,
            parent,
            directories.Concat(solutions)
                .OrderByDescending(entry => entry.IsDirectory)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray());
    }
}
