using System.Text;
using CodeAtlas.Core.Export;
using TokenAwareDictionaryCompression.Results;

namespace CodeAtlas.Core.OutputCompression;

internal sealed class CompressedOutputPublisher {
    public async Task<IReadOnlyList<string>> PublishAsync(CompressionOutputInput input, CompressionResult compressionResult, OpenAiTokenizationProfile profile, string compressedDirectory, CancellationToken cancellationToken) {
        Directory.CreateDirectory(compressedDirectory);

        var compressedByDocumentId = compressionResult.Documents
            .ToDictionary(document => document.Id, document => document.Content, StringComparer.Ordinal);
        var compressedFilePaths = new List<string>();
        var manifestFiles = new List<OutputCompressionManifestFile>();

        foreach (var sourceFile in input.SourceFiles) {
            cancellationToken.ThrowIfCancellationRequested();

            var sourceContent = await File.ReadAllTextAsync(sourceFile.SourcePath, Encoding.UTF8, cancellationToken);
            var destinationPath = Path.Combine(compressedDirectory, sourceFile.RelativePath);
            var destinationDirectory =
                Path.GetDirectoryName(destinationPath);

            if (!string.IsNullOrWhiteSpace(destinationDirectory)) {
                Directory.CreateDirectory(destinationDirectory);
            }

            await GeneratedTextFileWriter.WriteAsync(destinationPath, writer => MarkdownRegionRewriter.Write(writer, sourceContent, sourceFile.Regions, compressedByDocumentId, cancellationToken), cancellationToken);

            compressedFilePaths.Add(destinationPath);
            manifestFiles.Add(CreateManifestFile(sourceFile, compressedDirectory, destinationPath));
        }

        var manifest = CreateManifest(input, compressionResult, profile, compressedFilePaths.Count, manifestFiles);
        var readmePath = await CompressionArtifactWriter.WriteReadmeAsync(compressedDirectory, manifest, cancellationToken);
        var dictionaryPath = await CompressionArtifactWriter.WriteDictionaryAsync(compressedDirectory, compressionResult.Plan, cancellationToken);
        var manifestPath = await CompressionArtifactWriter.WriteManifestAsync(compressedDirectory, manifest, cancellationToken);

        return compressedFilePaths
            .Append(readmePath)
            .Append(dictionaryPath)
            .Append(manifestPath)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static OutputCompressionManifestFile CreateManifestFile(CompressionOutputSourceFile sourceFile, string compressedDirectory, string destinationPath) {
        return new OutputCompressionManifestFile {
            SourcePath = Normalize(sourceFile.RelativePath),
            CompressedPath = Normalize(Path.GetRelativePath(compressedDirectory, destinationPath)),
            CSharpBlockCount = sourceFile.Regions.Count(region => region.Kind == MarkdownRegionKind.CSharpCode),
            DependencyMapBlockCount = sourceFile.Regions.Count(region => region.Kind != MarkdownRegionKind.CSharpCode)
        };
    }

    private static OutputCompressionManifest CreateManifest(CompressionOutputInput input, CompressionResult compressionResult, OpenAiTokenizationProfile profile, int compressedFileCount, List<OutputCompressionManifestFile> files) {
        var statistics = compressionResult.Statistics;

        return new OutputCompressionManifest {
            GeneratedAt = DateTimeOffset.Now,
            TargetModel = profile.ModelId,
            TokenizerEncoding = profile.EncodingName,
            IsCompressed = true,
            SourceFileCount = input.SourceFiles.Count,
            CompressedFileCount = compressedFileCount,
            CSharpBlockCount = input.CSharpBlockCount,
            DependencyMapBlockCount = input.DependencyMapBlockCount,
            CandidateCount = input.CandidateCount,
            DiagnosticCount = input.DiagnosticCount,
            DictionaryEntryCount = compressionResult.Plan.Entries.Count,
            OriginalTokenCount = statistics.OriginalTokenCount,
            CompressedTokenCount = statistics.CompressedTokenCount,
            DictionaryTokenCount = statistics.DictionaryTokenCount,
            SavedTokenCount = statistics.SavedTokenCount,
            SavingsRatio = statistics.SavingsRatio,
            Files = files
        };
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
