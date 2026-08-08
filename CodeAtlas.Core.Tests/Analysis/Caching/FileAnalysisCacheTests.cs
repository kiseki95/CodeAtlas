using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Tests.Analysis.Caching;

public sealed class FileAnalysisCacheTests : IDisposable {
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task StoreAndLookup_RestoresCompleteAnalysisResult() {
        var sourcePath = await CreateSourceFileAsync("public sealed class Example { }");
        var cache = CreateCache();
        var lookup = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");

        Assert.Null(lookup.Result);
        await cache.StoreAsync(lookup, CreateAnalysisResult(sourcePath));

        var cached = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");

        Assert.NotNull(cached.Result);
        Assert.Equal("Sample.cs", cached.Result.RelativeFilePath);
        Assert.Equal("Example", Assert.Single(cached.Result.Namespaces));
        Assert.Equal("System", Assert.Single(cached.Result.UsingDirectives));
        Assert.Equal(7, cached.Result.RiskScore);
        Assert.Equal("class", Assert.Single(cached.Result.CodeChunks).Kind);
        Assert.Equal(new AnalysisCacheStatistics(1, 1, 1, 0), cache.Statistics);
    }

    [Fact]
    public async Task Lookup_WhenFileContentChanges_ReturnsCacheMiss() {
        var sourcePath = await CreateSourceFileAsync("public sealed class Before { }");
        var cache = CreateCache();
        var lookup = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");
        await cache.StoreAsync(lookup, CreateAnalysisResult(sourcePath));

        await File.WriteAllTextAsync(sourcePath, "public sealed class After { }");
        var changed = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");

        Assert.Null(changed.Result);
        Assert.Equal(2, cache.Statistics.MissCount);
    }

    [Fact]
    public async Task Lookup_WhenChunkSettingChanges_ReturnsCacheMiss() {
        var sourcePath = await CreateSourceFileAsync("public sealed class Example { }");
        var originalCache = CreateCache(120_000);
        var lookup = await originalCache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");
        await originalCache.StoreAsync(lookup, CreateAnalysisResult(sourcePath));

        var changedCache = CreateCache(1_000);
        var changed = await changedCache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");

        Assert.Null(changed.Result);
        Assert.Equal(1, changedCache.Statistics.MissCount);
        Assert.Equal(0, changedCache.Statistics.ErrorCount);
    }

    [Fact]
    public async Task Lookup_WhenCacheIsCorrupt_FallsBackToCacheMiss() {
        var sourcePath = await CreateSourceFileAsync("public sealed class Example { }");
        var cache = CreateCache();
        var lookup = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(lookup.EntryPath)!);
        await File.WriteAllTextAsync(lookup.EntryPath, "{");

        var corrupt = await cache.LookupAsync("Sample.csproj", sourcePath, "Sample.cs");

        Assert.Null(corrupt.Result);
        Assert.Equal(1, cache.Statistics.ErrorCount);
    }

    [Fact]
    public async Task Lookup_WhenCacheIsDisabled_DoesNotReadSourceFile() {
        var cache = new FileAnalysisCache(Path.Combine(_root, "cache"), 120_000, false);

        var lookup = await cache.LookupAsync("Sample.csproj", Path.Combine(_root, "missing.cs"), "missing.cs");

        Assert.Null(lookup.Result);
        Assert.Equal(1, cache.Statistics.MissCount);
        Assert.False(Directory.Exists(Path.Combine(_root, "cache")));
    }

    public void Dispose() {
        if (Directory.Exists(_root)) {
            Directory.Delete(_root, true);
        }
    }

    private FileAnalysisCache CreateCache(int maxCharsPerChunk = 120_000) => new(Path.Combine(_root, "cache"), maxCharsPerChunk, true);

    private async Task<string> CreateSourceFileAsync(string content) {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "Sample.cs");
        await File.WriteAllTextAsync(path, content);
        return path;
    }

    private static CodeFileAnalysisResult CreateAnalysisResult(string sourcePath) {
        var result = new CodeFileAnalysisResult {
            FilePath = sourcePath,
            RelativeFilePath = "Sample.cs",
            FileName = "Sample.cs",
            SourceCode = "public sealed class Example { }",
            RiskScore = 7
        };
        result.Namespaces.Add("Example");
        result.UsingDirectives.Add("System");
        result.InterfaceImplementations.Add(new InterfaceImplementationInfo("IExample", "Example"));
        result.Inheritances.Add(new InheritanceInfo("object", "Example"));
        result.DiRegistrations.Add(new DiRegistrationInfo("Scoped", "IExample", "Example", "Sample.cs", 1, "AddScoped<IExample, Example>()"));
        result.DiWrapperCandidates.Add(new DiWrapperCandidateInfo("Services", "AddExample", "Sample.cs", 1, "Services.AddExample"));
        result.ClassDependencies.Add(new ClassDependencyInfo("Example", "IDependency"));
        result.RiskReasons.Add("test risk");
        result.CodeChunks.Add(new CodeFileChunk { Index = 0, Kind = "class", Hint = "Example", Content = result.SourceCode });
        return result;
    }
}
