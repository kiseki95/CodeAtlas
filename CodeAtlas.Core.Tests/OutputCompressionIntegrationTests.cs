using System.Text;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.OutputCompression;

namespace CodeAtlas.Core.Tests;

public sealed class OutputCompressionIntegrationTests {
    [Fact]
    public async Task CompressAsync_PublishesCompleteCompressedPackageThroughStaging() {
        var root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        var markdownDirectory = OutputLayout.GetMarkdownDirectory(root);
        Directory.CreateDirectory(markdownDirectory);
        var sourcePath = Path.Combine(markdownDirectory, "sample.md");
        var repeatedSource = string.Join(Environment.NewLine, Enumerable.Range(0, 80).Select(index => $"public sealed class RepeatedService{index} {{ private readonly Company.Product.Contracts.IRepeatedDependency dependency; }}"));
        await File.WriteAllTextAsync(sourcePath, $"# Compression integration{Environment.NewLine}```csharp{Environment.NewLine}{repeatedSource}{Environment.NewLine}```{Environment.NewLine}unchanged-tail", new UTF8Encoding(false));
        var request = new AnalyzerRunRequest {
            EnableTokenCompression = true,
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
            Assert.Empty(Directory.EnumerateDirectories(root, $".{OutputLayout.CompressedDirectoryName}.*-*", SearchOption.TopDirectoryOnly));
        } finally {
            if (Directory.Exists(root)) {
                Directory.Delete(root, true);
            }
        }
    }
}
