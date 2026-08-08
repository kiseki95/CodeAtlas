using CodeAtlas.Core.Export;

namespace CodeAtlas.Core.Tests.Export;

public sealed class GeneratedOutputStagingTests {
    [Fact]
    public void Publish_ReplacesExistingDirectoryWithoutLeavingBackupOrStagingDirectories() {
        var root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        var targetDirectory = Path.Combine(root, "markdown");
        Directory.CreateDirectory(targetDirectory);
        File.WriteAllText(Path.Combine(targetDirectory, "old.md"), "old");

        try {
            using var staging = GeneratedOutputStaging.Create(targetDirectory);
            var stagingPath = GeneratedTextFileWriter.Write(staging.DirectoryPath, "new.md", new System.Text.StringBuilder("new"));

            var publishedPaths = staging.Publish([stagingPath]);

            Assert.Equal(Path.Combine(targetDirectory, "new.md"), Assert.Single(publishedPaths));
            Assert.Equal("new", File.ReadAllText(publishedPaths[0]));
            Assert.False(File.Exists(Path.Combine(targetDirectory, "old.md")));
            Assert.Empty(Directory.EnumerateDirectories(root, ".markdown.*-*", SearchOption.TopDirectoryOnly));
        } finally {
            if (Directory.Exists(root)) {
                Directory.Delete(root, true);
            }
        }
    }

    [Fact]
    public async Task WriteAsync_WhenCallbackFails_PreservesExistingFileAndRemovesTemporaryFile() {
        var root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "output.md");
        await File.WriteAllTextAsync(path, "old");

        try {
            await Assert.ThrowsAsync<InvalidOperationException>(() => GeneratedTextFileWriter.WriteAsync(path, writer => {
                writer.Write("partial");
                throw new InvalidOperationException("test failure");
            }));

            Assert.Equal("old", await File.ReadAllTextAsync(path));
            Assert.Empty(Directory.EnumerateFiles(root, "*.tmp", SearchOption.TopDirectoryOnly));
        } finally {
            Directory.Delete(root, true);
        }
    }
}
