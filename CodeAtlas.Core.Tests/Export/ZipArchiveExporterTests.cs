using System.IO.Compression;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Tests.Export;

public sealed class ZipArchiveExporterTests {
    [Fact]
    public void Export_NoneProducesNoArchive() {
        var root = CreateDirectory();
        try {
            Assert.Null(ZipArchiveExporter.Export("Sample.sln", root, ZipOutputMode.None, []));
            Assert.False(Directory.Exists(OutputLayout.GetArchivesDirectory(root)));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Export_UnsupportedModeThrows() {
        var root = CreateDirectory();
        try {
            Assert.Throws<ArgumentOutOfRangeException>(() => ZipArchiveExporter.Export("Sample.sln", root, (ZipOutputMode)999, []));
            Assert.Throws<ArgumentNullException>(() => ZipArchiveExporter.Export("Sample.sln", root, ZipOutputMode.SingleArchive, null!));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Export_SingleArchiveIncludesInternalAndExternalFilesOnceAndSkipsMissingPaths() {
        var root = CreateDirectory();
        var externalRoot = CreateDirectory();
        try {
            var markdownDirectory = OutputLayout.GetMarkdownDirectory(root);
            Directory.CreateDirectory(markdownDirectory);
            var internalPath = Path.Combine(markdownDirectory, "result.md");
            var externalPath = Path.Combine(externalRoot, "external.txt");
            File.WriteAllText(internalPath, "internal-content");
            File.WriteAllText(externalPath, "external-content");

            string[] filesToArchive = [internalPath, internalPath, externalPath, Path.Combine(root, "missing.md"), ""];
            var zipPath = ZipArchiveExporter.Export(Path.Combine(root, "Sample.sln"), root, ZipOutputMode.SingleArchive, filesToArchive);

            Assert.NotNull(zipPath);
            using var archive = ZipFile.OpenRead(zipPath);
            Assert.Equal(2, archive.Entries.Count);
            Assert.Equal([$"{OutputLayout.GetRelativeMarkdownDirectory()}/result.md", "external.txt"], archive.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal));
            Assert.Equal("internal-content", ReadEntry(archive, $"{OutputLayout.GetRelativeMarkdownDirectory()}/result.md"));
            Assert.Equal("external-content", ReadEntry(archive, "external.txt"));
        } finally {
            DeleteDirectory(root);
            DeleteDirectory(externalRoot);
        }
    }

    [Fact]
    public void CreateTemporaryArchivePath_UsesArchiveDirectorySoAccessRulesAreInheritedFromOutput() {
        var archivesDirectory = Path.Combine(CreateDirectory(), OutputLayout.ArchivesDirectoryName);
        try {
            var temporaryPath = ZipArchiveExporter.CreateTemporaryArchivePath(archivesDirectory);

            Assert.Equal(Path.GetFullPath(archivesDirectory), Path.GetDirectoryName(Path.GetFullPath(temporaryPath)));
            Assert.EndsWith(".zip.tmp", temporaryPath, StringComparison.OrdinalIgnoreCase);
        } finally {
            DeleteDirectory(Path.GetDirectoryName(archivesDirectory)!);
        }
    }

    private static string ReadEntry(ZipArchive archive, string name) {
        using var reader = new StreamReader(archive.GetEntry(name)!.Open());
        return reader.ReadToEnd();
    }

    private static string CreateDirectory() {
        var path = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path) {
        if (Directory.Exists(path)) {
            Directory.Delete(path, true);
        }
    }
}
