namespace CodeAtlas.Core.OutputCompression;

internal sealed class OutputCompressionManifest {
    public int SchemaVersion { get; set; } = 3;
    public DateTimeOffset GeneratedAt { get; set; }
    public string TargetModel { get; set; } = "";
    public string TokenizerEncoding { get; set; } = "";
    public string TokenCountMethod { get; set; } = "BPE";
    public string TokenCountScope { get; set; } = "CompressibleRegionsAndDictionary";

    public bool IsCompressed { get; set; }

    public int SourceFileCount { get; set; }
    public int CompressedFileCount { get; set; }
    public int CSharpBlockCount { get; set; }
    public int DependencyMapBlockCount { get; set; }
    public int CandidateCount { get; set; }
    public int DiagnosticCount { get; set; }
    public int DictionaryEntryCount { get; set; }

    public int OriginalTokenCount { get; set; }
    public int CompressedTokenCount { get; set; }
    public int DictionaryTokenCount { get; set; }
    public int SavedTokenCount { get; set; }
    public double SavingsRatio { get; set; }

    public List<OutputCompressionManifestFile> Files { get; set; } = [];
}

internal sealed class OutputCompressionManifestFile {
    public string SourcePath { get; set; } = "";
    public string CompressedPath { get; set; } = "";
    public int CSharpBlockCount { get; set; }
    public int DependencyMapBlockCount { get; set; }
}
