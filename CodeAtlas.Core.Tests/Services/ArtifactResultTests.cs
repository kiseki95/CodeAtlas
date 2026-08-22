using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class ArtifactResultTests {
    [Fact]
    public void ResultFactory_MapsUncompressedArtifactLocationsCountsAndCacheStatistics() {
        var root = CreateDirectory();
        try {
            var directories = AnalysisOutputDirectories.Create(root);
            var preparation = CreatePreparation(root);
            var compression = new OutputCompressionResult { ArchiveFilePaths = ["one.md", "two.md"], OriginalTokenCount = 100, CompressedTokenCount = 80, SavedTokenCount = 20, SavingsRatio = 0.2 };

            var result = AnalyzerRunResultFactory.Create("Sample.sln", directories, 3, preparation, compression, ["history.json", "latest.json"], "review.zip", new AnalysisCacheStatistics(7, 5, 4, 1));

            Assert.Equal(directories.Markdown, result.MarkdownDirectory);
            Assert.Equal(directories.Archives, result.ArchivesDirectory);
            Assert.Equal(directories.Metadata, result.MetadataDirectory);
            Assert.Equal(4, result.OutputFileCount);
            Assert.Equal(3, result.ProjectCount);
            Assert.Equal(7, result.CachedFileCount);
            Assert.Equal(5, result.AnalyzedFileCount);
            Assert.Equal(4, result.AnalysisCacheWriteCount);
            Assert.Equal(1, result.AnalysisCacheErrorCount);
            Assert.Equal("review.zip", result.ZipArchivePath);
            Assert.Equal(preparation.ExportedMarkdownPaths, result.ExportedMarkdownPaths);
            Assert.False(result.IsTokenCompressed);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void ResultFactory_WhenCompressedExposesOnlyCompressedMarkdownArtifacts() {
        var root = CreateDirectory();
        try {
            var directories = AnalysisOutputDirectories.Create(root);
            var preparation = CreatePreparation(root);
            var compressedPaths = new[] { "compressed.md", "dictionary.txt", "manifest.json" };
            var compression = new OutputCompressionResult {
                IsCompressed = true,
                ArchiveFilePaths = compressedPaths,
                GeneratedArtifactPaths = compressedPaths,
                OriginalTokenCount = 100,
                CompressedTokenCount = 60,
                SavedTokenCount = 40,
                SavingsRatio = 0.4
            };

            var result = AnalyzerRunResultFactory.Create("Sample.sln", directories, 1, preparation, compression, ["latest.json"], null, new AnalysisCacheStatistics(0, 1, 1, 0));

            Assert.Equal(directories.Compressed, result.MarkdownDirectory);
            Assert.Empty(result.ExportedMarkdownPaths);
            Assert.Equal(compressedPaths, result.ExportedCompressedPaths);
            Assert.True(result.IsTokenCompressed);
            Assert.Equal(100, result.CompressionOriginalTokenCount);
            Assert.Equal(60, result.CompressionCompressedTokenCount);
            Assert.Equal(40, result.CompressionSavedTokenCount);
            Assert.Equal(0.4, result.CompressionSavingsRatio);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void CompressionLogger_CoversDisabledFailurePassThroughAndCompressedOutcomes() {
        var logger = new RecordingLogger();

        CompressionResultLogger.Log(logger, new OutputCompressionResult(), "compressed");
        Assert.Empty(logger.Messages);

        CompressionResultLogger.Log(logger, new OutputCompressionResult { IsEnabled = true, FailureReason = "failure" }, "compressed");
        Assert.Equal(2, logger.Warnings.Count);
        Assert.Contains("failure", logger.Warnings);

        logger.Clear();
        CompressionResultLogger.Log(logger, CreateCompressionResult(isCompressed: false), "compressed");
        Assert.Equal(4, logger.Information.Count);
        Assert.Contains(logger.Information, message => message.Contains("model=gpt-5.5", StringComparison.Ordinal));
        Assert.Contains(logger.Information, message => message.Contains("files=2", StringComparison.Ordinal));
        Assert.Contains(logger.Information, message => message.Contains("saved=40", StringComparison.Ordinal));

        logger.Clear();
        CompressionResultLogger.Log(logger, CreateCompressionResult(isCompressed: true), "圧縮Markdown");
        Assert.Equal(5, logger.Information.Count);
        Assert.Contains("Token compression completed.", logger.Information);
        Assert.Contains("Compressed output: 圧縮Markdown", logger.Information);

        logger.Clear();
        var failedWithStatistics = CreateCompressionResult(isCompressed: false, failureReason: "failure-with-statistics");
        CompressionResultLogger.Log(logger, failedWithStatistics, "compressed");
        Assert.Equal(2, logger.Warnings.Count);
        Assert.Equal(3, logger.Information.Count);
    }

    private static OutputCompressionResult CreateCompressionResult(bool isCompressed, string? failureReason = null) => new() {
        IsEnabled = true,
        IsCompressed = isCompressed,
        FailureReason = failureReason,
        TargetModel = "gpt-5.5",
        TokenizerEncoding = "o200k_base",
        SourceFileCount = 2,
        CSharpBlockCount = 3,
        DependencyMapBlockCount = 1,
        CandidateCount = 8,
        DiagnosticCount = 0,
        DictionaryEntryCount = 4,
        OriginalTokenCount = 100,
        CompressedTokenCount = 60,
        DictionaryTokenCount = 5,
        SavedTokenCount = 40,
        SavingsRatio = 0.4
    };

    private static AnalysisOutputPreparation CreatePreparation(string root) => new() {
        ExportedMarkdownPaths = [Path.Combine(root, "one.md"), Path.Combine(root, "two.md")],
        ExportedMetadataPaths = [Path.Combine(root, "history.json")],
        StagedSnapshotPath = Path.Combine(root, "history.json")
    };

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

    private sealed class RecordingLogger : IAnalysisLogger {
        public List<string> Information { get; } = [];
        public List<string> Warnings { get; } = [];
        public List<string> Errors { get; } = [];
        public IEnumerable<string> Messages => Information.Concat(Warnings).Concat(Errors);

        public void Info(string message) => Information.Add(message);
        public void Warn(string message) => Warnings.Add(message);
        public void Error(string message) => Errors.Add(message);

        public void Clear() {
            Information.Clear();
            Warnings.Clear();
            Errors.Clear();
        }
    }
}
