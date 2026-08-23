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
    private readonly Func<OpenAiTokenizationProfile, ITokenCounter> _tokenCounterFactory;
    private readonly CompressedOutputPublisher _publisher;

    public OutputCompressionCoordinator()
        : this(new CSharpCompressionCandidateProvider(), new DictionaryCompressor(), profile => new OpenAiTokenCounter(profile)) {
    }

    internal OutputCompressionCoordinator(CSharpCompressionCandidateProvider candidateProvider, DictionaryCompressor compressor, ITokenCounter tokenCounter)
        : this(candidateProvider, compressor, _ => tokenCounter ?? throw new ArgumentNullException(nameof(tokenCounter))) {
    }

    internal OutputCompressionCoordinator(CSharpCompressionCandidateProvider candidateProvider, DictionaryCompressor compressor, Func<OpenAiTokenizationProfile, ITokenCounter> tokenCounterFactory) {
        _inputBuilder = new CompressionInputBuilder(candidateProvider ?? throw new ArgumentNullException(nameof(candidateProvider)));
        _compressor = compressor ?? throw new ArgumentNullException(nameof(compressor));
        _tokenCounterFactory = tokenCounterFactory ?? throw new ArgumentNullException(nameof(tokenCounterFactory));
        _publisher = new CompressedOutputPublisher();
    }

    public async Task<OutputCompressionResult> CompressAsync(IReadOnlyCollection<string> generatedFilePaths, string outputRootDirectory, AnalyzerRunRequest request,
        CancellationToken cancellationToken = default) {
        var sourcePaths = CompressionInputBuilder.SelectSourcePaths(generatedFilePaths);
        var compressedDirectory = OutputLayout.GetCompressedDirectory(outputRootDirectory);
        var tokenizationProfile = OpenAiTokenizationProfile.Resolve(request.TargetModel);

        if (!request.EnableTokenCompression) {
            DeleteCompressionArtifacts(compressedDirectory);
            return OutputCompressionResultFactory.PassThrough(isEnabled: false, sourcePaths, tokenizationProfile);
        }

        try {
            var input = await _inputBuilder.BuildAsync(sourcePaths, compressedDirectory, cancellationToken);

            if (input.Documents.Count == 0) {
                DeleteCompressionArtifacts(compressedDirectory);
                return OutputCompressionResultFactory.PassThrough(isEnabled: true, sourcePaths, tokenizationProfile, input.SourceFiles.Count);
            }

            // Compress performs planning and threshold evaluation internally.
            // Calling Analyze first would repeat the same expensive work.
            var tokenCounter = _tokenCounterFactory(tokenizationProfile);
            var compressionResult = _compressor.Compress(input.Documents, input.Candidates, tokenCounter, CreateCompressionOptions(request));

            if (!compressionResult.IsCompressed) {
                DeleteCompressionArtifacts(compressedDirectory);
                return OutputCompressionResultFactory.NotCompressed(input, sourcePaths, compressionResult.Statistics, tokenizationProfile);
            }

            var outputInput = CompressionOutputInput.Create(input);
            input = null!;
            using var staging = GeneratedOutputStaging.Create(compressedDirectory);
            var stagingArtifactPaths = await _publisher.PublishAsync(outputInput, compressionResult, tokenizationProfile, staging.DirectoryPath, cancellationToken);
            var artifactPaths = staging.Publish(stagingArtifactPaths);

            return OutputCompressionResultFactory.Compressed(outputInput, artifactPaths, compressionResult.Statistics, compressionResult.Plan.Entries.Count, tokenizationProfile);
        } catch (OperationCanceledException) {
            throw;
        } catch (Exception ex) {
            DeleteCompressionArtifacts(compressedDirectory);
            return OutputCompressionResultFactory.Failure(sourcePaths, ex, tokenizationProfile);
        }
    }

    private static void DeleteCompressionArtifacts(string reviewDirectory) {
        var artifactNames = new[] { "00_README_TOKEN_COMPRESSION.md", "00_compression-dictionary.txt", OutputLayout.CompressionManifestFileName };
        foreach (var artifactName in artifactNames) {
            try {
                File.Delete(Path.Combine(reviewDirectory, artifactName));
            } catch (IOException) {
            } catch (UnauthorizedAccessException) {
            }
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
