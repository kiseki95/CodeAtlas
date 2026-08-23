using System.Text;
using System.Text.Json;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Tests;

public sealed class OutputCompressionIntegrationTests {
    [Theory]
    [InlineData(OpenAiTargetModel.Gpt54, "gpt-5.4")]
    [InlineData(OpenAiTargetModel.Gpt55, "gpt-5.5")]
    public async Task CompressAsync_PublishesCompleteCompressedPackageThroughStaging(OpenAiTargetModel targetModel, string modelId) {
        var root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(root);
        Directory.CreateDirectory(markdownDirectory);
        var sourcePath = Path.Combine(markdownDirectory, "sample.md");
        var repeatedLines = Enumerable.Range(0, 80).Select(index => $"public sealed class RepeatedService{index} {{ private readonly Company.Product.Contracts.IRepeatedDependency dependency; }}");
        var repeatedSource = string.Join(Environment.NewLine, repeatedLines);
        var source = $"# Compression integration{Environment.NewLine}```csharp{Environment.NewLine}{repeatedSource}{Environment.NewLine}```{Environment.NewLine}unchanged-tail";
        await File.WriteAllTextAsync(sourcePath, source, new UTF8Encoding(false));
        var request = new AnalyzerRunRequest {
            EnableTokenCompression = true,
            TargetModel = targetModel,
            CompressionMinimumOccurrenceCount = 2,
            CompressionMinimumEntryTokenSavings = 1,
            CompressionMinimumTotalTokenSavings = 1,
            CompressionMinimumSavingsRatio = 0
        };

        try {
            var result = await new OutputCompressionCoordinator().CompressAsync([sourcePath], root, request);

            Assert.True(result.IsCompressed, $"Failure={result.FailureReason}; Candidates={result.CandidateCount}; Saved={result.SavedTokenCount}; Ratio={result.SavingsRatio}");
            var compressedMarkdownPath = result.GeneratedArtifactPaths.Single(path => path.EndsWith("sample.md", StringComparison.OrdinalIgnoreCase));
            var compressedMarkdown = await File.ReadAllTextAsync(compressedMarkdownPath);
            Assert.Contains("# Compression integration", compressedMarkdown, StringComparison.Ordinal);
            Assert.Contains("unchanged-tail", compressedMarkdown, StringComparison.Ordinal);
            Assert.Contains(result.GeneratedArtifactPaths, path => Path.GetFileName(path) == "compression-manifest.json");
            Assert.Contains(result.GeneratedArtifactPaths, path => Path.GetFileName(path) == "00_compression-dictionary.txt");
            Assert.Contains(result.GeneratedArtifactPaths, path => Path.GetFileName(path) == "00_README_TOKEN_COMPRESSION.md");
            Assert.False((await File.ReadAllBytesAsync(compressedMarkdownPath)).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));
            var manifestPath = result.GeneratedArtifactPaths.Single(path => Path.GetFileName(path) == "compression-manifest.json");
            using var manifest = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
            Assert.Equal(3, manifest.RootElement.GetProperty("SchemaVersion").GetInt32());
            Assert.Equal(modelId, manifest.RootElement.GetProperty("TargetModel").GetString());
            Assert.Equal("o200k_base", manifest.RootElement.GetProperty("TokenizerEncoding").GetString());
            Assert.Equal("BPE", manifest.RootElement.GetProperty("TokenCountMethod").GetString());
            Assert.Equal("CompressibleRegionsAndDictionary", manifest.RootElement.GetProperty("TokenCountScope").GetString());
            Assert.True(manifest.RootElement.GetProperty("IsCompressed").GetBoolean());
            Assert.Equal(1, manifest.RootElement.GetProperty("SourceFileCount").GetInt32());
            Assert.Equal(result.DictionaryEntryCount, manifest.RootElement.GetProperty("DictionaryEntryCount").GetInt32());
            Assert.Equal(1, manifest.RootElement.GetProperty("Files").GetArrayLength());
            Assert.Equal($"{OutputLayout.MarkdownDirectoryName}/sample.md", manifest.RootElement.GetProperty("Files")[0].GetProperty("SourcePath").GetString());
            var readmePath = result.GeneratedArtifactPaths.Single(path => Path.GetFileName(path) == "00_README_TOKEN_COMPRESSION.md");
            var readme = await File.ReadAllTextAsync(readmePath);
            Assert.Contains($"Target model: {modelId}", readme, StringComparison.Ordinal);
            Assert.Contains("Tokenizer: o200k_base (BPE)", readme, StringComparison.Ordinal);
            Assert.Empty(Directory.EnumerateDirectories(root, $".{OutputLayout.ReviewDirectoryName}.*-*", SearchOption.TopDirectoryOnly));
        } finally {
            if (Directory.Exists(root)) {
                Directory.Delete(root, true);
            }
        }
    }

    [Fact]
    public async Task CompressAsync_WhenDisabledPassesThroughSourcesAndRemovesCompressionMetadata() {
        var root = CreateDirectory();
        try {
            var sourcePath = CreateMarkdown(root, "plain.md", "# Plain Markdown");
            var compressedDirectory = OutputLayout.GetCompressedDirectory(root);
            Directory.CreateDirectory(compressedDirectory);
            await WriteCompressionArtifactsAsync(compressedDirectory);

            string[] sourcePaths = [sourcePath, sourcePath, Path.Combine(root, "missing.md")];
            var result = await new OutputCompressionCoordinator().CompressAsync(sourcePaths, root, new AnalyzerRunRequest { EnableTokenCompression = false });

            Assert.False(result.IsEnabled);
            Assert.False(result.IsCompressed);
            Assert.Equal(sourcePath, Assert.Single(result.ArchiveFilePaths));
            Assert.Empty(result.GeneratedArtifactPaths);
            Assert.True(Directory.Exists(compressedDirectory));
            AssertCompressionArtifactsRemoved(compressedDirectory);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task CompressAsync_WithoutCompressibleRegionsPassesThroughAndReportsSourceCount() {
        var root = CreateDirectory();
        try {
            var sourcePath = CreateMarkdown(root, "plain.md", "# Plain Markdown without fenced code");
            var compressedDirectory = OutputLayout.GetCompressedDirectory(root);
            Directory.CreateDirectory(compressedDirectory);
            await WriteCompressionArtifactsAsync(compressedDirectory);

            var result = await new OutputCompressionCoordinator().CompressAsync([sourcePath], root, new AnalyzerRunRequest { EnableTokenCompression = true });

            Assert.True(result.IsEnabled);
            Assert.False(result.IsCompressed);
            Assert.Equal(1, result.SourceFileCount);
            Assert.Equal(0, result.CSharpBlockCount);
            Assert.Equal(sourcePath, Assert.Single(result.ArchiveFilePaths));
            Assert.True(Directory.Exists(compressedDirectory));
            AssertCompressionArtifactsRemoved(compressedDirectory);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task CompressAsync_WhenSavingsThresholdIsNotMetKeepsOriginalArtifacts() {
        var root = CreateDirectory();
        try {
            var repeatedLines = Enumerable.Range(0, 30).Select(index => $"public sealed class Service{index} {{ Company.Product.Contracts.ISharedDependency dependency; }}");
            var repeatedSource = string.Join(Environment.NewLine, repeatedLines);
            var sourcePath = CreateMarkdown(root, "threshold.md", $"```csharp{Environment.NewLine}{repeatedSource}{Environment.NewLine}```");
            var request = new AnalyzerRunRequest {
                EnableTokenCompression = true,
                TargetModel = OpenAiTargetModel.Gpt54,
                CompressionMinimumOccurrenceCount = 2,
                CompressionMinimumEntryTokenSavings = 1,
                CompressionMinimumTotalTokenSavings = int.MaxValue,
                CompressionMinimumSavingsRatio = 1
            };

            var result = await new OutputCompressionCoordinator().CompressAsync([sourcePath], root, request);

            Assert.True(result.IsEnabled);
            Assert.False(result.IsCompressed);
            Assert.True(result.CandidateCount > 0);
            Assert.Equal("gpt-5.4", result.TargetModel);
            Assert.Equal("o200k_base", result.TokenizerEncoding);
            Assert.Equal(sourcePath, Assert.Single(result.ArchiveFilePaths));
            Assert.Empty(result.GeneratedArtifactPaths);
            Assert.True(Directory.Exists(OutputLayout.GetCompressedDirectory(root)));
            Assert.False(OutputLayout.HasCompressionArtifacts(root));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task CompressAsync_WhenCanceledPreservesPreviousCompressedArtifacts() {
        var root = CreateDirectory();
        try {
            var sourcePath = CreateMarkdown(root, "cancel.md", "```csharp\nnamespace Company.Product; public class Api { }\n```");
            var compressedDirectory = OutputLayout.GetCompressedDirectory(root);
            Directory.CreateDirectory(compressedDirectory);
            var previousPath = Path.Combine(compressedDirectory, "previous.md");
            await File.WriteAllTextAsync(previousPath, "previous");
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            var request = new AnalyzerRunRequest { EnableTokenCompression = true };
            Task<OutputCompressionResult> CompressAsync() => new OutputCompressionCoordinator().CompressAsync([sourcePath], root, request, cancellation.Token);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(CompressAsync);

            Assert.Equal("previous", await File.ReadAllTextAsync(previousPath));
            Assert.Empty(Directory.EnumerateDirectories(root, $".{OutputLayout.ReviewDirectoryName}.staging-*", SearchOption.TopDirectoryOnly));
        } finally {
            DeleteDirectory(root);
        }
    }

    private static string CreateMarkdown(string root, string fileName, string content) {
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(root);
        Directory.CreateDirectory(markdownDirectory);
        var path = Path.Combine(markdownDirectory, fileName);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }

    private static async Task WriteCompressionArtifactsAsync(string directory) {
        await File.WriteAllTextAsync(Path.Combine(directory, "00_README_TOKEN_COMPRESSION.md"), "readme");
        await File.WriteAllTextAsync(Path.Combine(directory, "00_compression-dictionary.txt"), "dictionary");
        await File.WriteAllTextAsync(Path.Combine(directory, OutputLayout.CompressionManifestFileName), "{}");
    }

    private static void AssertCompressionArtifactsRemoved(string directory) {
        Assert.False(File.Exists(Path.Combine(directory, "00_README_TOKEN_COMPRESSION.md")));
        Assert.False(File.Exists(Path.Combine(directory, "00_compression-dictionary.txt")));
        Assert.False(File.Exists(Path.Combine(directory, OutputLayout.CompressionManifestFileName)));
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
