using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CodeAtlas.Core.Analysis.Caching;

internal sealed class FileAnalysisCache {
    private const int SchemaVersion = 3;
    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly string _cacheDirectory;
    private readonly bool _enabled;
    private readonly IAnalysisLogger? _logger;
    private readonly string _scopeIdentity;
    private int _hitCount;
    private int _missCount;
    private int _writeCount;
    private int _errorCount;

    public FileAnalysisCache(string cacheDirectory, bool enabled, IAnalysisLogger? logger = null, string? scopeIdentity = null) {
        _cacheDirectory = Path.GetFullPath(cacheDirectory);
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

    public async Task<FileAnalysisCacheLookup> LookupAsync(string projectIdentity, string filePath, string relativeFilePath, AnalysisCacheContext analysisContext, CancellationToken cancellationToken = default) {
        var entryPath = GetEntryPath(projectIdentity, relativeFilePath);

        if (!_enabled) {
            Interlocked.Increment(ref _missCount);
                return new FileAnalysisCacheLookup(entryPath, "", analysisContext.Fingerprint, null);
        }

        try {
            var contentHash = await ComputeContentHashAsync(filePath, cancellationToken);

            if (!File.Exists(entryPath)) {
                Interlocked.Increment(ref _missCount);
                return new FileAnalysisCacheLookup(entryPath, contentHash, analysisContext.Fingerprint, null);
            }

            await using var stream = new FileStream(entryPath, FileMode.Open, FileAccess.Read, FileShare.Read, 16_384, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var entry = await JsonSerializer.DeserializeAsync<FileAnalysisCacheEntry>(stream, SerializerOptions, cancellationToken);

            if (!IsReusable(entry, contentHash, analysisContext)) {
                Interlocked.Increment(ref _missCount);
                return new FileAnalysisCacheLookup(entryPath, contentHash, analysisContext.Fingerprint, null);
            }

            Interlocked.Increment(ref _hitCount);
            return new FileAnalysisCacheLookup(entryPath, contentHash, analysisContext.Fingerprint, entry!.Result!.ToAnalysisResult(filePath, relativeFilePath));
        } catch (OperationCanceledException) {
            throw;
        } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) {
            Interlocked.Increment(ref _missCount);
            Interlocked.Increment(ref _errorCount);
            _logger?.Warn($"[AnalysisCache] キャッシュを読み込めないため再解析します: {relativeFilePath} ({exception.Message})");
            return new FileAnalysisCacheLookup(entryPath, "", analysisContext.Fingerprint, null);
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
                ContentHash = lookup.ContentHash,
                AnalysisContextFingerprint = lookup.AnalysisContextFingerprint,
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

    private bool IsReusable(FileAnalysisCacheEntry? entry, string contentHash, AnalysisCacheContext analysisContext) => entry is not null
        && entry.SchemaVersion == SchemaVersion
        && string.Equals(entry.ContentHash, contentHash, StringComparison.Ordinal)
        && entry.Result?.IsComplete == true
        && string.Equals(entry.AnalysisContextFingerprint, analysisContext.Fingerprint, StringComparison.Ordinal)
        && analysisContext.Matches(entry.Result);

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

internal sealed record FileAnalysisCacheLookup(string EntryPath, string ContentHash, string AnalysisContextFingerprint, CodeFileAnalysisResult? Result);

internal sealed record AnalysisCacheStatistics(int HitCount, int MissCount, int WriteCount, int ErrorCount);

internal sealed record AnalysisCacheContext(LanguageVersion LanguageVersion, string[] PreprocessorSymbols, string Fingerprint) {
    public static AnalysisCacheContext Create(CSharpParseOptions? parseOptions) {
        parseOptions ??= CSharpParseOptions.Default;
        var symbols = parseOptions.PreprocessorSymbolNames.Order(StringComparer.Ordinal).ToArray();
        var fingerprintSource = $"language={parseOptions.LanguageVersion};documentation={parseOptions.DocumentationMode};kind={parseOptions.Kind};symbols={string.Join(",", symbols)}";
        return new AnalysisCacheContext(parseOptions.LanguageVersion, symbols, ComputeFingerprint(fingerprintSource));
    }

    public static AnalysisCacheContext Create(Project project) {
        var context = Create(project.ParseOptions as CSharpParseOptions);
        var builder = new StringBuilder();
        builder.Append(context.Fingerprint).Append('|').Append(project.AssemblyName).Append('|');
        AppendCompilationOptions(builder, project.CompilationOptions as CSharpCompilationOptions);
        AppendFileIdentity(builder, project.FilePath);

        foreach (var reference in project.MetadataReferences.OrderBy(reference => reference.Display, StringComparer.Ordinal)) {
            builder.Append("metadata:").Append(reference.Display).Append(':').Append(reference.Properties.Kind).Append(':').Append(reference.Properties.EmbedInteropTypes).Append(':');
            builder.AppendJoin(',', reference.Properties.Aliases.Order(StringComparer.Ordinal)).Append('|');
        }

        var referencedProjects = project.ProjectReferences.Select(reference => project.Solution.GetProject(reference.ProjectId)).Where(referencedProject => referencedProject is not null).OrderBy(referencedProject => referencedProject!.Name, StringComparer.Ordinal).ThenBy(referencedProject => referencedProject!.FilePath, StringComparer.Ordinal);
        foreach (var referencedProject in referencedProjects) {
            builder.Append("project:").Append(referencedProject?.Name).Append(':');
            AppendFileIdentity(builder, referencedProject?.FilePath);
        }

        return context with { Fingerprint = ComputeFingerprint(builder.ToString()) };
    }

    public bool Matches(CodeFileAnalysisCacheData result) => result.CSharpLanguageVersion == LanguageVersion
        && PreprocessorSymbols.SequenceEqual(result.PreprocessorSymbols, StringComparer.Ordinal);

    private static void AppendCompilationOptions(StringBuilder builder, CSharpCompilationOptions? options) {
        if (options is null) {
            return;
        }

        builder.Append("compilation:").Append(options.OutputKind).Append(':').Append(options.OptimizationLevel).Append(':').Append(options.Platform).Append(':')
            .Append(options.NullableContextOptions).Append(':').Append(options.AllowUnsafe).Append(':').Append(options.CheckOverflow).Append(':').Append(options.WarningLevel).Append(':')
            .Append(options.GeneralDiagnosticOption).Append('|');
        foreach (var diagnostic in options.SpecificDiagnosticOptions.OrderBy(pair => pair.Key, StringComparer.Ordinal)) {
            builder.Append(diagnostic.Key).Append('=').Append(diagnostic.Value).Append(';');
        }
    }

    private static void AppendFileIdentity(StringBuilder builder, string? path) {
        if (string.IsNullOrWhiteSpace(path)) {
            builder.Append("(none)|");
            return;
        }

        var fullPath = Path.GetFullPath(path);
        builder.Append(fullPath.Replace('\\', '/')).Append(':');
        if (File.Exists(fullPath)) {
            var file = new FileInfo(fullPath);
            builder.Append(file.Length);
            if (!IsBuildArtifactPath(fullPath)) {
                builder.Append(':').Append(file.LastWriteTimeUtc.Ticks);
            }
        } else {
            builder.Append("missing");
        }
        builder.Append('|');
    }

    private static bool IsBuildArtifactPath(string? path) => !string.IsNullOrWhiteSpace(path)
        && Path.GetFullPath(path).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(segment => segment.Equals("bin", StringComparison.OrdinalIgnoreCase) || segment.Equals("obj", StringComparison.OrdinalIgnoreCase));

    private static string ComputeFingerprint(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

internal sealed class FileAnalysisCacheEntry {
    public int SchemaVersion { get; set; }
    public string ContentHash { get; set; } = "";
    public string AnalysisContextFingerprint { get; set; } = "";
    public CodeFileAnalysisCacheData? Result { get; set; }
}

internal sealed class CodeFileAnalysisCacheData {
    public string SourceCode { get; set; } = "";
    public LanguageVersion CSharpLanguageVersion { get; set; } = LanguageVersion.Default;
    public string[] PreprocessorSymbols { get; set; } = [];
    public string[] Namespaces { get; set; } = [];
    public string[] UsingDirectives { get; set; } = [];
    public List<InterfaceImplementationInfo> InterfaceImplementations { get; set; } = [];
    public List<InheritanceInfo> Inheritances { get; set; } = [];
    public List<DiRegistrationInfo> DiRegistrations { get; set; } = [];
    public List<DiWrapperCandidateInfo> DiWrapperCandidates { get; set; } = [];
    public List<ClassDependencyInfo> ClassDependencies { get; set; } = [];
    public int RiskScore { get; set; }
    public List<string> RiskReasons { get; set; } = [];

    public bool IsComplete => SourceCode is not null
        && PreprocessorSymbols is not null
        && Namespaces is not null
        && UsingDirectives is not null
        && InterfaceImplementations is not null
        && Inheritances is not null
        && DiRegistrations is not null
        && DiWrapperCandidates is not null
        && ClassDependencies is not null
        && RiskReasons is not null;

    public static CodeFileAnalysisCacheData FromAnalysisResult(CodeFileAnalysisResult result) => new() {
        SourceCode = result.SourceCode,
        CSharpLanguageVersion = result.CSharpLanguageVersion,
        PreprocessorSymbols = result.PreprocessorSymbols.Order(StringComparer.Ordinal).ToArray(),
        Namespaces = result.Namespaces.Order(StringComparer.Ordinal).ToArray(),
        UsingDirectives = result.UsingDirectives.Order(StringComparer.Ordinal).ToArray(),
        InterfaceImplementations = [.. result.InterfaceImplementations],
        Inheritances = [.. result.Inheritances],
        DiRegistrations = [.. result.DiRegistrations],
        DiWrapperCandidates = [.. result.DiWrapperCandidates],
        ClassDependencies = [.. result.ClassDependencies],
        RiskScore = result.RiskScore,
        RiskReasons = [.. result.RiskReasons]
    };

    public CodeFileAnalysisResult ToAnalysisResult(string filePath, string relativeFilePath) {
        var result = new CodeFileAnalysisResult {
            FilePath = Path.GetFullPath(filePath),
            RelativeFilePath = relativeFilePath,
            FileName = Path.GetFileName(filePath),
            SourceCode = SourceCode,
            CSharpLanguageVersion = CSharpLanguageVersion,
            RiskScore = RiskScore
        };

        result.PreprocessorSymbols.UnionWith(PreprocessorSymbols);
        result.Namespaces.UnionWith(Namespaces);
        result.UsingDirectives.UnionWith(UsingDirectives);
        result.InterfaceImplementations.AddRange(InterfaceImplementations);
        result.Inheritances.AddRange(Inheritances);
        result.DiRegistrations.AddRange(DiRegistrations);
        result.DiWrapperCandidates.AddRange(DiWrapperCandidates);
        result.ClassDependencies.AddRange(ClassDependencies);
        result.RiskReasons.AddRange(RiskReasons);
        return result;
    }
}
