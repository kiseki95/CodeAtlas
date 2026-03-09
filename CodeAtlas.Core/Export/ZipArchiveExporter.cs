using CodeAtlas.Core.Models;
using System.IO.Compression;

namespace CodeAtlas.Core.Export;

internal static class ZipArchiveExporter {
    public static string? Export(
        string solutionPath,
        string outputRootDirectory,
        ZipOutputMode mode,
        IReadOnlyCollection<string> filesToArchive) {
        if (mode == ZipOutputMode.None) {
            return null;
        }

        if (filesToArchive is null) {
            throw new ArgumentNullException(nameof(filesToArchive));
        }

        return mode switch {
            ZipOutputMode.SingleArchive => CreateSingleArchive(solutionPath, outputRootDirectory, filesToArchive),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "未対応のZIP出力モードです。")
        };
    }

    private static string CreateSingleArchive(
        string solutionPath,
        string outputRootDirectory,
        IReadOnlyCollection<string> filesToArchive) {
        var archivesDirectory = OutputLayout.GetArchivesDirectory(outputRootDirectory);
        Directory.CreateDirectory(archivesDirectory);

        var solutionName = Path.GetFileNameWithoutExtension(solutionPath);
        if (string.IsNullOrWhiteSpace(solutionName)) {
            solutionName = "solution";
        }

        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var zipFileName = $"{solutionName}.review.{timestamp}.zip";
        var finalZipPath = Path.Combine(archivesDirectory, zipFileName);

        var tempZipPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");

        try {
            var normalizedOutputRoot = Path.GetFullPath(outputRootDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            var targetFiles = filesToArchive
                .Where(static x => !string.IsNullOrWhiteSpace(x))
                .Select(Path.GetFullPath)
                .Where(File.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(static x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            using (var archiveStream = new FileStream(tempZipPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: false)) {
                foreach (var filePath in targetFiles) {
                    var entryName = filePath.StartsWith(normalizedOutputRoot, StringComparison.OrdinalIgnoreCase)
                        ? Path.GetRelativePath(outputRootDirectory, filePath)
                        : Path.GetFileName(filePath);

                    archive.CreateEntryFromFile(
                        filePath,
                        entryName.Replace('\\', '/'),
                        CompressionLevel.Fastest);
                }
            }

            if (File.Exists(finalZipPath)) {
                File.Delete(finalZipPath);
            }

            File.Move(tempZipPath, finalZipPath);
            return finalZipPath;
        } finally {
            if (File.Exists(tempZipPath)) {
                File.Delete(tempZipPath);
            }
        }
    }
}