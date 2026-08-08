using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using TokenAwareDictionaryCompression;
using TokenAwareDictionaryCompression.Configuration;
using TokenAwareDictionaryCompression.CSharp;
using TokenAwareDictionaryCompression.Tokenization;

namespace CodeAtlas.Core.OutputCompression;

internal sealed class OutputCompressionCoordinator {
    private readonly CompressionInputBuilder _inputBuilder;
    private readonly DictionaryCompressor _compressor;
    private readonly ITokenCounter _tokenCounter;
    private readonly CompressedOutputPublisher _publisher;

    public OutputCompressionCoordinator()
        : this(new CSharpCompressionCandidateProvider(), new DictionaryCompressor(), new ApproximateTokenCounter()) {
    }

    internal OutputCompressionCoordinator(CSharpCompressionCandidateProvider candidateProvider, DictionaryCompressor compressor, ITokenCounter tokenCounter) {
        _inputBuilder = new CompressionInputBuilder(candidateProvider ?? throw new ArgumentNullException(nameof(candidateProvider)));
        _compressor = compressor ??
            throw new ArgumentNullException(nameof(compressor));
        _tokenCounter = tokenCounter ??
            throw new ArgumentNullException(nameof(tokenCounter));
        _publisher = new CompressedOutputPublisher();
    }

    public async Task<OutputCompressionResult> CompressAsync(IReadOnlyCollection<string> generatedFilePaths, string outputRootDirectory, AnalyzerRunRequest request, CancellationToken cancellationToken = default) {
        var sourcePaths = CompressionInputBuilder.SelectSourcePaths(generatedFilePaths);
        var compressedDirectory = OutputLayout.GetCompressedDirectory(outputRootDirectory);

        if (!request.EnableTokenCompression) {
            CompressionDirectoryCleaner.TryDelete(compressedDirectory);
            return OutputCompressionResultFactory.PassThrough(isEnabled: false, sourcePaths);
        }

        try {
            var input = await _inputBuilder.BuildAsync(sourcePaths, outputRootDirectory, cancellationToken);

            if (input.Documents.Count == 0) {
                CompressionDirectoryCleaner.TryDelete(compressedDirectory);
                return OutputCompressionResultFactory.PassThrough(isEnabled: true, sourcePaths, input.SourceFiles.Count);
            }

            // Compress performs planning and threshold evaluation internally.
            // Calling Analyze first would repeat the same expensive work.
            var compressionResult = _compressor.Compress(input.Documents, input.Candidates, _tokenCounter, CreateCompressionOptions(request));

            if (!compressionResult.IsCompressed) {
                CompressionDirectoryCleaner.TryDelete(compressedDirectory);
                return OutputCompressionResultFactory.NotCompressed(input, sourcePaths, compressionResult.Statistics);
            }

            var outputInput = CompressionOutputInput.Create(input);
            input = null!;
            using var staging = GeneratedOutputStaging.Create(compressedDirectory);
            var stagingArtifactPaths = await _publisher.PublishAsync(outputInput, compressionResult, staging.DirectoryPath, cancellationToken);
            var artifactPaths = staging.Publish(stagingArtifactPaths);

            return OutputCompressionResultFactory.Compressed(outputInput, artifactPaths, compressionResult.Statistics, compressionResult.Plan.Entries.Count);
        } catch (OperationCanceledException) {
            throw;
        } catch (Exception ex) {
            return OutputCompressionResultFactory.Failure(sourcePaths, ex);
        }
    }

    private static CompressionOptions CreateCompressionOptions(AnalyzerRunRequest request) {
        return new CompressionOptions {
            MinimumOccurrenceCount =
                request.CompressionMinimumOccurrenceCount,
            MinimumEntryTokenSavings =
                request.CompressionMinimumEntryTokenSavings,
            MinimumTotalTokenSavings =
                request.CompressionMinimumTotalTokenSavings,
            MinimumSavingsRatio =
                request.CompressionMinimumSavingsRatio
        };
    }
}
