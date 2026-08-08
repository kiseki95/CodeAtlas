using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Caching;

internal sealed class FileAnalysisCache {
    private const int SchemaVersion = 1;
    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly string _cacheDirectory;
    private readonly int _maxCharsPerChunk;
    private readonly bool _enabled;
    private readonly IAnalysisLogger? _logger;
    private readonly string _scopeIdentity;
    private int _hitCount;
    private int _missCount;
    private int _writeCount;
    private int _errorCount;

    public FileAnalysisCache(string cacheDirectory, int maxCharsPerChunk, bool enabled, IAnalysisLogger? logger = null, string? scopeIdentity = null) {
        _cacheDirectory = Path.GetFullPath(cacheDirectory);
        _maxCharsPerChunk = maxCharsPerChunk;
        _enabled = enabled;
        _logger = logger;
        _scopeIdentity = scopeIdentity ?? "";
    }

    public bool IsEnabled => _enabled;

    public AnalysisCacheStatistics Statistics => new(Volatile.Read(ref _hitCount), Volatile.Read(ref _missCount), Volatile.Read(ref _writeCount), Volatile.Read(ref _errorCount));

    public static string GetDefaultDirectory(string solutionPath) {
        var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var cacheRoot = string.IsNullOrWhiteSpace(localApplicationData) ? Path.GetTempPath() : localApplicationData;
        var solutionIdentity = NormalizeIdentity(Path.GetFullPath(solutionPath));
        var solutionKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(solutionIdentity)));
        return Path.Combine(cacheRoot, "CodeAtlas", "analysis-cache", solutionKey);
    }

    public async Task<FileAnalysisCacheLookup> LookupAsync(string projectIdentity, string filePath, string relativeFilePath, CancellationToken cancellationToken = default) {
        var entryPath = GetEntryPath(projectIdentity, relativeFilePath);

        if (!_enabled) {
            Interlocked.Increment(ref _missCount);
            return new FileAnalysisCacheLookup(entryPath, "", null);
        }

        try {
            var contentHash = await ComputeContentHashAsync(filePath, cancellationToken);

            if (!File.Exists(entryPath)) {
                Interlocked.Increment(ref _missCount);
                return new FileAnalysisCacheLookup(entryPath, contentHash, null);
            }

            await using var stream = new FileStream(entryPath, FileMode.Open, FileAccess.Read, FileShare.Read, 16_384, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var entry = await JsonSerializer.DeserializeAsync<FileAnalysisCacheEntry>(stream, SerializerOptions, cancellationToken);

            if (!IsReusable(entry, contentHash)) {
                Interlocked.Increment(ref _missCount);
                return new FileAnalysisCacheLookup(entryPath, contentHash, null);
            }

            Interlocked.Increment(ref _hitCount);
            return new FileAnalysisCacheLookup(entryPath, contentHash, entry!.Result!.ToAnalysisResult(filePath, relativeFilePath));
        } catch (OperationCanceledException) {
            throw;
        } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) {
            Interlocked.Increment(ref _missCount);
            Interlocked.Increment(ref _errorCount);
            _logger?.Warn($"[AnalysisCache] キャッシュを読み込めないため再解析します: {relativeFilePath} ({exception.Message})");
            return new FileAnalysisCacheLookup(entryPath, "", null);
        }
    }

    public async Task StoreAsync(FileAnalysisCacheLookup lookup, CodeFileAnalysisResult result, CancellationToken cancellationToken = default) {
        if (!_enabled || string.IsNullOrEmpty(lookup.ContentHash)) {
            return;
        }

        var temporaryPath = lookup.EntryPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try {
            Directory.CreateDirectory(_cacheDirectory);
            var entry = new FileAnalysisCacheEntry {
                SchemaVersion = SchemaVersion,
                MaxCharsPerChunk = _maxCharsPerChunk,
                ContentHash = lookup.ContentHash,
                Result = CodeFileAnalysisCacheData.FromAnalysisResult(result)
            };

            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 16_384, FileOptions.Asynchronous)) {
                await JsonSerializer.SerializeAsync(stream, entry, SerializerOptions, cancellationToken);
            }

            File.Move(temporaryPath, lookup.EntryPath, true);
            Interlocked.Increment(ref _writeCount);
        } catch (OperationCanceledException) {
            TryDelete(temporaryPath);
            throw;
        } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) {
            TryDelete(temporaryPath);
            Interlocked.Increment(ref _errorCount);
            _logger?.Warn($"[AnalysisCache] キャッシュを保存できませんでした: {result.RelativeFilePath} ({exception.Message})");
        }
    }

    private string GetEntryPath(string projectIdentity, string relativeFilePath) {
        var identity = NormalizeIdentity(_scopeIdentity) + "\n" + NormalizeIdentity(projectIdentity) + "\n" + NormalizeIdentity(relativeFilePath);
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        return Path.Combine(_cacheDirectory, key + ".json");
    }

    private bool IsReusable(FileAnalysisCacheEntry? entry, string contentHash) => entry is not null
        && entry.SchemaVersion == SchemaVersion
        && entry.MaxCharsPerChunk == _maxCharsPerChunk
        && string.Equals(entry.ContentHash, contentHash, StringComparison.Ordinal)
        && entry.Result?.IsComplete == true;

    private static async Task<string> ComputeContentHashAsync(string filePath, CancellationToken cancellationToken) {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
    }

    private static string NormalizeIdentity(string value) => value.Replace('\\', '/').Trim().ToUpperInvariant();

    private static void TryDelete(string path) {
        try {
            File.Delete(path);
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        }
    }
}

internal sealed record FileAnalysisCacheLookup(string EntryPath, string ContentHash, CodeFileAnalysisResult? Result);

internal sealed record AnalysisCacheStatistics(int HitCount, int MissCount, int WriteCount, int ErrorCount);

internal sealed class FileAnalysisCacheEntry {
    public int SchemaVersion { get; set; }
    public int MaxCharsPerChunk { get; set; }
    public string ContentHash { get; set; } = "";
    public CodeFileAnalysisCacheData? Result { get; set; }
}

internal sealed class CodeFileAnalysisCacheData {
    public string SourceCode { get; set; } = "";
    public string[] Namespaces { get; set; } = [];
    public string[] UsingDirectives { get; set; } = [];
    public List<InterfaceImplementationInfo> InterfaceImplementations { get; set; } = [];
    public List<InheritanceInfo> Inheritances { get; set; } = [];
    public List<DiRegistrationInfo> DiRegistrations { get; set; } = [];
    public List<DiWrapperCandidateInfo> DiWrapperCandidates { get; set; } = [];
    public List<ClassDependencyInfo> ClassDependencies { get; set; } = [];
    public int RiskScore { get; set; }
    public List<string> RiskReasons { get; set; } = [];
    public List<CachedCodeFileChunk> CodeChunks { get; set; } = [];

    public bool IsComplete => SourceCode is not null
        && Namespaces is not null
        && UsingDirectives is not null
        && InterfaceImplementations is not null
        && Inheritances is not null
        && DiRegistrations is not null
        && DiWrapperCandidates is not null
        && ClassDependencies is not null
        && RiskReasons is not null
        && CodeChunks is not null;

    public static CodeFileAnalysisCacheData FromAnalysisResult(CodeFileAnalysisResult result) => new() {
        SourceCode = result.SourceCode,
        Namespaces = result.Namespaces.Order(StringComparer.Ordinal).ToArray(),
        UsingDirectives = result.UsingDirectives.Order(StringComparer.Ordinal).ToArray(),
        InterfaceImplementations = [.. result.InterfaceImplementations],
        Inheritances = [.. result.Inheritances],
        DiRegistrations = [.. result.DiRegistrations],
        DiWrapperCandidates = [.. result.DiWrapperCandidates],
        ClassDependencies = [.. result.ClassDependencies],
        RiskScore = result.RiskScore,
        RiskReasons = [.. result.RiskReasons],
        CodeChunks = result.CodeChunks.Select(CachedCodeFileChunk.FromAnalysisResult).ToList()
    };

    public CodeFileAnalysisResult ToAnalysisResult(string filePath, string relativeFilePath) {
        var result = new CodeFileAnalysisResult {
            FilePath = Path.GetFullPath(filePath),
            RelativeFilePath = relativeFilePath,
            FileName = Path.GetFileName(filePath),
            SourceCode = SourceCode,
            RiskScore = RiskScore
        };

        result.Namespaces.UnionWith(Namespaces);
        result.UsingDirectives.UnionWith(UsingDirectives);
        result.InterfaceImplementations.AddRange(InterfaceImplementations);
        result.Inheritances.AddRange(Inheritances);
        result.DiRegistrations.AddRange(DiRegistrations);
        result.DiWrapperCandidates.AddRange(DiWrapperCandidates);
        result.ClassDependencies.AddRange(ClassDependencies);
        result.RiskReasons.AddRange(RiskReasons);
        result.CodeChunks.AddRange(CodeChunks.Select(chunk => chunk.ToAnalysisResult()));
        return result;
    }
}

internal sealed class CachedCodeFileChunk {
    public int Index { get; set; }
    public string Kind { get; set; } = "";
    public string Hint { get; set; } = "";
    public string Content { get; set; } = "";

    public static CachedCodeFileChunk FromAnalysisResult(CodeFileChunk chunk) => new() { Index = chunk.Index, Kind = chunk.Kind, Hint = chunk.Hint, Content = chunk.Content };

    public CodeFileChunk ToAnalysisResult() => new() { Index = Index, Kind = Kind, Hint = Hint, Content = Content };
}
