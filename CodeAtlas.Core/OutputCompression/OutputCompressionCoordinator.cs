using System.Text;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using TokenAwareDictionaryCompression;
using TokenAwareDictionaryCompression.Configuration;
using TokenAwareDictionaryCompression.CSharp;
using TokenAwareDictionaryCompression.CSharp.Configuration;
using TokenAwareDictionaryCompression.Documents;
using TokenAwareDictionaryCompression.Tokenization;

namespace CodeAtlas.Core.OutputCompression;

internal sealed class OutputCompressionCoordinator {
    private readonly CSharpCompressionCandidateProvider _candidateProvider;
    private readonly DictionaryCompressor _compressor;
    private readonly ITokenCounter _tokenCounter;

    public OutputCompressionCoordinator()
        : this(
            new CSharpCompressionCandidateProvider(),
            new DictionaryCompressor(),
            new ApproximateTokenCounter()) {
    }

    internal OutputCompressionCoordinator(
        CSharpCompressionCandidateProvider candidateProvider,
        DictionaryCompressor compressor,
        ITokenCounter tokenCounter) {
        _candidateProvider = candidateProvider ??
            throw new ArgumentNullException(nameof(candidateProvider));

        _compressor = compressor ??
            throw new ArgumentNullException(nameof(compressor));

        _tokenCounter = tokenCounter ??
            throw new ArgumentNullException(nameof(tokenCounter));
    }

    public async Task<OutputCompressionResult> CompressAsync(
        IReadOnlyCollection<string> generatedFilePaths,
        string outputRootDirectory,
        AnalyzerRunRequest request,
        CancellationToken cancellationToken = default) {
        var sourcePaths = generatedFilePaths
            .Where(static x => !string.IsNullOrWhiteSpace(x))
            .Select(Path.GetFullPath)
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static x => x, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (!request.EnableTokenCompression) {
            return CreatePassThrough(
                isEnabled: false,
                sourcePaths);
        }

        var compressedDirectory =
            OutputLayout.GetCompressedDirectory(outputRootDirectory);

        try {
            DeleteDirectoryIfExists(compressedDirectory);

            var contexts =
                await LoadSourceFilesAsync(
                    sourcePaths,
                    outputRootDirectory,
                    cancellationToken);

            var allBlocks = contexts
                .SelectMany(x => x.Blocks)
                .ToArray();

            if (allBlocks.Length == 0) {
                return CreatePassThrough(
                    isEnabled: true,
                    sourcePaths,
                    sourceFileCount: contexts.Count);
            }

            var sourceDocuments = allBlocks
                .Select(block =>
                    new SourceDocument(
                        block.DocumentId,
                        block.Content))
                .ToArray();

            var extraction = _candidateProvider.Analyze(
                sourceDocuments,
                CreateCSharpCandidateOptions(),
                cancellationToken);

            var compressionOptions =
                CreateCompressionOptions(request);

            /*
             * Compress() は圧縮条件を満たさない場合に、
             * Empty plan と original==compressed の統計へ置き換える。
             *
             * そのため、見送り理由を診断できるよう、
             * 先に Analyze() で提案Planと実際の推定統計を取得する。
             */
            var compressionAnalysis = _compressor.Analyze(
                sourceDocuments,
                extraction.Candidates,
                _tokenCounter,
                compressionOptions);

            if (!compressionAnalysis.ShouldCompress) {
                var statistics1 =
                    compressionAnalysis.Statistics;

                return new OutputCompressionResult {
                    IsEnabled = true,
                    IsCompressed = false,
                    ArchiveFilePaths = sourcePaths,
                    GeneratedArtifactPaths =
                        Array.Empty<string>(),
                    SourceFileCount = contexts.Count,
                    CSharpBlockCount = allBlocks.Length,
                    CandidateCount =
                        extraction.Candidates.Count,
                    DiagnosticCount =
                        extraction.Diagnostics.Count,
                    DictionaryEntryCount =
                        compressionAnalysis
                            .ProposedPlan
                            .Entries
                            .Count,
                    OriginalTokenCount =
                        statistics1.OriginalTokenCount,
                    CompressedTokenCount =
                        statistics1.CompressedTokenCount,
                    DictionaryTokenCount =
                        statistics1.DictionaryTokenCount,
                    SavedTokenCount =
                        statistics1.SavedTokenCount,
                    SavingsRatio =
                        statistics1.SavingsRatio
                };
            }

            var compressionResult = _compressor.Compress(
                sourceDocuments,
                extraction.Candidates,
                _tokenCounter,
                compressionOptions);

            if (!compressionResult.IsCompressed) {
                var statistics2 =
                    compressionAnalysis.Statistics;

                return new OutputCompressionResult {
                    IsEnabled = true,
                    IsCompressed = false,
                    FailureReason =
                        "圧縮分析では条件を満たしましたが、圧縮結果が未圧縮として返されました。",
                    ArchiveFilePaths = sourcePaths,
                    GeneratedArtifactPaths =
                        Array.Empty<string>(),
                    SourceFileCount = contexts.Count,
                    CSharpBlockCount = allBlocks.Length,
                    CandidateCount =
                        extraction.Candidates.Count,
                    DiagnosticCount =
                        extraction.Diagnostics.Count,
                    DictionaryEntryCount =
                        compressionAnalysis
                            .ProposedPlan
                            .Entries
                            .Count,
                    OriginalTokenCount =
                        statistics2.OriginalTokenCount,
                    CompressedTokenCount =
                        statistics2.CompressedTokenCount,
                    DictionaryTokenCount =
                        statistics2.DictionaryTokenCount,
                    SavedTokenCount =
                        statistics2.SavedTokenCount,
                    SavingsRatio =
                        statistics2.SavingsRatio
                };
            }

            Directory.CreateDirectory(compressedDirectory);

            var compressedByDocumentId =
                compressionResult.Documents.ToDictionary(
                    x => x.Id,
                    x => x.Content,
                    StringComparer.Ordinal);

            var compressedFilePaths = new List<string>();
            var manifestFiles =
                new List<OutputCompressionManifestFile>();

            foreach (var context in contexts) {
                cancellationToken.ThrowIfCancellationRequested();

                var rewritten =
                    MarkdownCSharpBlockRewriter.Rewrite(
                        context.Content,
                        context.Blocks,
                        compressedByDocumentId);

                var destinationPath = Path.Combine(
                    compressedDirectory,
                    context.RelativePath);

                var destinationDirectory =
                    Path.GetDirectoryName(destinationPath);

                if (!string.IsNullOrWhiteSpace(
                        destinationDirectory)) {
                    Directory.CreateDirectory(
                        destinationDirectory);
                }

                await File.WriteAllTextAsync(
                    destinationPath,
                    rewritten,
                    new UTF8Encoding(false),
                    cancellationToken);

                compressedFilePaths.Add(destinationPath);

                manifestFiles.Add(
                    new OutputCompressionManifestFile {
                        SourcePath =
                            Normalize(context.RelativePath),
                        CompressedPath = Normalize(
                            Path.GetRelativePath(
                                compressedDirectory,
                                destinationPath)),
                        CSharpBlockCount =
                            context.Blocks.Count
                    });
            }

            var statistics =
                compressionResult.Statistics;

            var manifest = new OutputCompressionManifest {
                GeneratedAt = DateTimeOffset.Now,
                IsCompressed = true,
                SourceFileCount = contexts.Count,
                CompressedFileCount =
                    compressedFilePaths.Count,
                CSharpBlockCount = allBlocks.Length,
                CandidateCount =
                    extraction.Candidates.Count,
                DiagnosticCount =
                    extraction.Diagnostics.Count,
                DictionaryEntryCount =
                    compressionResult.Plan.Entries.Count,
                OriginalTokenCount =
                    statistics.OriginalTokenCount,
                CompressedTokenCount =
                    statistics.CompressedTokenCount,
                DictionaryTokenCount =
                    statistics.DictionaryTokenCount,
                SavedTokenCount =
                    statistics.SavedTokenCount,
                SavingsRatio =
                    statistics.SavingsRatio,
                Files = manifestFiles
            };

            var readmePath =
                await CompressionArtifactWriter
                    .WriteReadmeAsync(
                        compressedDirectory,
                        manifest,
                        cancellationToken);

            var dictionaryPath =
                await CompressionArtifactWriter
                    .WriteDictionaryAsync(
                        compressedDirectory,
                        compressionResult.Plan,
                        cancellationToken);

            var manifestPath =
                await CompressionArtifactWriter
                    .WriteManifestAsync(
                        compressedDirectory,
                        manifest,
                        cancellationToken);

            var artifactPaths = compressedFilePaths
                .Append(readmePath)
                .Append(dictionaryPath)
                .Append(manifestPath)
                .OrderBy(
                    x => x,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return new OutputCompressionResult {
                IsEnabled = true,
                IsCompressed = true,
                ArchiveFilePaths = artifactPaths,
                GeneratedArtifactPaths = artifactPaths,
                SourceFileCount = contexts.Count,
                CSharpBlockCount = allBlocks.Length,
                CandidateCount =
                    extraction.Candidates.Count,
                DiagnosticCount =
                    extraction.Diagnostics.Count,
                DictionaryEntryCount =
                    compressionResult.Plan.Entries.Count,
                OriginalTokenCount =
                    statistics.OriginalTokenCount,
                CompressedTokenCount =
                    statistics.CompressedTokenCount,
                DictionaryTokenCount =
                    statistics.DictionaryTokenCount,
                SavedTokenCount =
                    statistics.SavedTokenCount,
                SavingsRatio =
                    statistics.SavingsRatio
            };
        } catch (OperationCanceledException) {
            TryDeleteDirectory(compressedDirectory);
            throw;
        } catch (Exception ex) {
            // Compression is optional. A stale output directory can be locked
            // briefly by OneDrive, antivirus software, or Explorer. Cleanup
            // must not hide the original error or abort the normal export.
            TryDeleteDirectory(compressedDirectory);

            return new OutputCompressionResult {
                IsEnabled = true,
                IsCompressed = false,
                FailureReason =
                    $"{ex.GetType().Name}: {ex.Message}",
                ArchiveFilePaths = sourcePaths,
                GeneratedArtifactPaths =
                    Array.Empty<string>(),
                SourceFileCount = sourcePaths.Length
            };
        }
    }

    private static CSharpCandidateOptions
        CreateCSharpCandidateOptions() {
        return new CSharpCandidateOptions {
            IncludeNamespaceDeclarations = true,
            IncludeUsingDirectives = true,
            IncludeUsingAliases = true,
            IncludeStaticUsings = true,
            IncludeQualifiedNames = true,
            IncludeNamespacePrefixes = true,
            IncludeNodesWithDiagnostics = true,
            AllowNonWhitespaceTrivia = false,
            ThrowOnSyntaxErrors = false,
            MinimumNameSegmentCount = 2,
            MinimumCandidateCharacterLength = 8
        };
    }

    private static CompressionOptions
        CreateCompressionOptions(
            AnalyzerRunRequest request) {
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

    private static async Task<List<SourceFileContext>>
        LoadSourceFilesAsync(
            IReadOnlyCollection<string> sourcePaths,
            string outputRootDirectory,
            CancellationToken cancellationToken) {
        var result = new List<SourceFileContext>();

        foreach (var sourcePath in sourcePaths) {
            cancellationToken.ThrowIfCancellationRequested();

            var content = await File.ReadAllTextAsync(
                sourcePath,
                Encoding.UTF8,
                cancellationToken);

            var relativePath = GetSafeRelativePath(
                outputRootDirectory,
                sourcePath);

            var blocks =
                string.Equals(
                    Path.GetExtension(sourcePath),
                    ".md",
                    StringComparison.OrdinalIgnoreCase)
                    ? MarkdownCSharpBlockExtractor.Extract(
                        sourcePath,
                        relativePath,
                        content)
                    : Array.Empty<ExtractedCSharpBlock>();

            result.Add(
                new SourceFileContext(
                    sourcePath,
                    relativePath,
                    content,
                    blocks));
        }

        return result;
    }

    private static string GetSafeRelativePath(
        string outputRootDirectory,
        string sourcePath) {
        var relativePath = Path.GetRelativePath(
            Path.GetFullPath(outputRootDirectory),
            Path.GetFullPath(sourcePath));

        if (relativePath == ".." ||
            relativePath.StartsWith(
                ".." + Path.DirectorySeparatorChar,
                StringComparison.Ordinal) ||
            relativePath.StartsWith(
                "../",
                StringComparison.Ordinal)) {
            return Path.Combine(
                "external",
                Path.GetFileName(sourcePath));
        }

        return relativePath;
    }

    private static OutputCompressionResult CreatePassThrough(
        bool isEnabled,
        IReadOnlyList<string> sourcePaths,
        int? sourceFileCount = null) {
        return new OutputCompressionResult {
            IsEnabled = isEnabled,
            IsCompressed = false,
            ArchiveFilePaths = sourcePaths,
            GeneratedArtifactPaths =
                Array.Empty<string>(),
            SourceFileCount =
                sourceFileCount ?? sourcePaths.Count
        };
    }

    private static void DeleteDirectoryIfExists(
        string directory) {
        const int maxAttempts = 4;

        for (var attempt = 1; attempt <= maxAttempts; attempt++) {
            if (!Directory.Exists(directory)) {
                return;
            }

            try {
                ClearReadOnlyAttributes(directory);
                Directory.Delete(
                    directory,
                    recursive: true);
                return;
            } catch (Exception ex) when (
                attempt < maxAttempts &&
                ex is IOException or UnauthorizedAccessException) {
                Thread.Sleep(100 * attempt);
            }
        }
    }

    private static void TryDeleteDirectory(string directory) {
        try {
            DeleteDirectoryIfExists(directory);
        } catch (IOException) {
            // Best-effort cleanup. The next run will retry before writing.
        } catch (UnauthorizedAccessException) {
            // Best-effort cleanup. The original failure is more useful.
        }
    }

    private static void ClearReadOnlyAttributes(string directory) {
        foreach (var path in Directory.EnumerateFileSystemEntries(
                     directory,
                     "*",
                     SearchOption.AllDirectories)) {
            try {
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReadOnly) != 0) {
                    File.SetAttributes(
                        path,
                        attributes & ~FileAttributes.ReadOnly);
                }
            } catch (FileNotFoundException) {
                // A synchronizer may remove an entry while it is enumerated.
            } catch (DirectoryNotFoundException) {
                // A synchronizer may remove an entry while it is enumerated.
            }
        }

        var directoryAttributes = File.GetAttributes(directory);
        if ((directoryAttributes & FileAttributes.ReadOnly) != 0) {
            File.SetAttributes(
                directory,
                directoryAttributes & ~FileAttributes.ReadOnly);
        }
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');

    private sealed record SourceFileContext(
        string SourcePath,
        string RelativePath,
        string Content,
        IReadOnlyList<ExtractedCSharpBlock> Blocks);
}
