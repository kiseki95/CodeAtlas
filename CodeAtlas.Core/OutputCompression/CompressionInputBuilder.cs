using System.Text;
using TokenAwareDictionaryCompression.Candidates;
using TokenAwareDictionaryCompression.CSharp;
using TokenAwareDictionaryCompression.CSharp.Configuration;
using TokenAwareDictionaryCompression.Documents;

namespace CodeAtlas.Core.OutputCompression;

internal sealed class CompressionInputBuilder {
    private readonly CSharpCompressionCandidateProvider _candidateProvider;

    public CompressionInputBuilder(
        CSharpCompressionCandidateProvider candidateProvider) {
        _candidateProvider = candidateProvider ??
            throw new ArgumentNullException(nameof(candidateProvider));
    }

    public static string[] SelectSourcePaths(
        IEnumerable<string> generatedFilePaths) {
        return generatedFilePaths
            .Where(static path =>
                !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static path =>
                path,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<CompressionInput> BuildAsync(
        IReadOnlyCollection<string> sourcePaths,
        string outputRootDirectory,
        CancellationToken cancellationToken) {
        var sourceFiles = await LoadSourceFilesAsync(
            sourcePaths,
            outputRootDirectory,
            cancellationToken);
        var regions = sourceFiles
            .SelectMany(file => file.Regions)
            .ToArray();
        var csharpRegions = regions
            .Where(region =>
                region.Kind == MarkdownRegionKind.CSharpCode)
            .ToArray();
        var dependencyMapRegions = regions
            .Where(region =>
                region.Kind != MarkdownRegionKind.CSharpCode)
            .ToArray();
        var documents = CreateDocuments(regions);

        var csharpExtraction = _candidateProvider.Analyze(
            CreateDocuments(csharpRegions),
            CreateCSharpCandidateOptions(),
            cancellationToken);
        var dependencyMapCandidates =
            DependencyMapCandidateProvider.ExtractCandidates(
                CreateDocuments(dependencyMapRegions),
                cancellationToken);

        return new CompressionInput(
            sourceFiles,
            documents,
            MergeCandidates(
                csharpExtraction.Candidates.Concat(
                    dependencyMapCandidates)),
            csharpExtraction.Diagnostics.Count,
            csharpRegions.Length,
            dependencyMapRegions.Length);
    }

    private static SourceDocument[] CreateDocuments(
        IEnumerable<ExtractedMarkdownRegion> regions) {
        return regions
            .Select(region => new SourceDocument(
                region.DocumentId,
                region.Content))
            .ToArray();
    }

    private static async Task<IReadOnlyList<CompressionSourceFile>>
        LoadSourceFilesAsync(
            IReadOnlyCollection<string> sourcePaths,
            string outputRootDirectory,
            CancellationToken cancellationToken) {
        var sourceFiles = new List<CompressionSourceFile>();

        foreach (var sourcePath in sourcePaths) {
            cancellationToken.ThrowIfCancellationRequested();

            var content = await File.ReadAllTextAsync(
                sourcePath,
                Encoding.UTF8,
                cancellationToken);
            var relativePath = GetSafeRelativePath(
                outputRootDirectory,
                sourcePath);
            var regions = string.Equals(
                Path.GetExtension(sourcePath),
                ".md",
                StringComparison.OrdinalIgnoreCase)
                ? MarkdownCompressibleRegionExtractor.Extract(
                    sourcePath,
                    relativePath,
                    content)
                : Array.Empty<ExtractedMarkdownRegion>();

            sourceFiles.Add(new CompressionSourceFile(
                sourcePath,
                relativePath,
                content,
                regions));
        }

        return sourceFiles;
    }

    private static IReadOnlyList<ReplacementCandidate>
        MergeCandidates(
            IEnumerable<ReplacementCandidate> candidates) {
        return candidates
            .GroupBy(
                candidate => candidate.Value,
                StringComparer.Ordinal)
            .Select(group => new ReplacementCandidate(
                group.Key,
                group.Min(candidate => candidate.Kind),
                group
                    .SelectMany(candidate => candidate.Occurrences)
                    .DistinctBy(occurrence => (
                        occurrence.DocumentId,
                        occurrence.Start,
                        occurrence.Length))
                    .OrderBy(occurrence =>
                        occurrence.DocumentId,
                        StringComparer.Ordinal)
                    .ThenBy(occurrence => occurrence.Start)))
            .OrderBy(candidate => candidate.Kind)
            .ThenBy(candidate =>
                candidate.Value,
                StringComparer.Ordinal)
            .ToArray();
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
            relativePath.StartsWith("../", StringComparison.Ordinal)) {
            return Path.Combine(
                "external",
                Path.GetFileName(sourcePath));
        }

        return relativePath;
    }
}
