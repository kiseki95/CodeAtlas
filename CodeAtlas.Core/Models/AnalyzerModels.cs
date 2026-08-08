namespace CodeAtlas.Core.Models;

internal sealed class SolutionAnalysisResult {
    public string SolutionName { get; set; } = "";
    public string SolutionPath { get; set; } = "";
    public List<ProjectAnalysisResult> Projects { get; } = [];
    public List<DependencyViolation> DependencyViolations { get; } = [];
    public List<NonCodeFileAnalysisResult> SolutionLevelFiles { get; } = [];
}

internal sealed class ProjectAnalysisResult {
    public string ProjectName { get; set; } = "";
    public string ProjectPath { get; set; } = "";
    public string RelativeProjectPath { get; set; } = "";
    public string? LayerName { get; set; }

    public List<string> ProjectReferences { get; } = [];
    public List<CodeFileAnalysisResult> CodeFiles { get; } = [];
    public List<NonCodeFileAnalysisResult> NonCodeFiles { get; } = [];

    public Dictionary<string, HashSet<string>> NamespaceMap { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> UsingCounts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> InterfaceMap { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> InheritanceMap { get; } = new(StringComparer.Ordinal);

    public List<DiRegistrationInfo> DiRegistrations { get; } = [];
    public List<DiWrapperCandidateInfo> DiWrapperCandidates { get; } = [];
    public Dictionary<string, HashSet<string>> ClassDependencyMap { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> NamespaceDependencyMap { get; } = new(StringComparer.Ordinal);

    public bool ContainsFile(string fullPath) {
        var normalized = Path.GetFullPath(fullPath);

        return CodeFiles.Any(x => string.Equals(x.FilePath, normalized, StringComparison.OrdinalIgnoreCase))
               || NonCodeFiles.Any(x => string.Equals(x.FilePath, normalized, StringComparison.OrdinalIgnoreCase));
    }
}

internal sealed record ClassDependencyInfo(string ClassName, string DependencyTypeName);

internal sealed class CodeFileChunk {
    public int Index { get; set; }
    public string Kind { get; set; } = "";
    public string Hint { get; set; } = "";
    public string Content { get; set; } = "";
    public int Length => Content.Length;
}

internal sealed class CodeFileAnalysisResult {
    public string FilePath { get; set; } = "";
    public string RelativeFilePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public Microsoft.CodeAnalysis.CSharp.LanguageVersion CSharpLanguageVersion { get; set; } = Microsoft.CodeAnalysis.CSharp.LanguageVersion.Default;
    public HashSet<string> PreprocessorSymbols { get; } = new(StringComparer.Ordinal);

    public HashSet<string> Namespaces { get; } = new(StringComparer.Ordinal);
    public HashSet<string> UsingDirectives { get; } = new(StringComparer.Ordinal);
    public List<InterfaceImplementationInfo> InterfaceImplementations { get; } = [];
    public List<InheritanceInfo> Inheritances { get; } = [];
    public List<DiRegistrationInfo> DiRegistrations { get; } = [];
    public List<DiWrapperCandidateInfo> DiWrapperCandidates { get; } = [];
    public List<ClassDependencyInfo> ClassDependencies { get; } = [];

    public int RiskScore { get; set; }
    public List<string> RiskReasons { get; } = [];
}

internal sealed class NonCodeFileAnalysisResult {
    public string FilePath { get; set; } = "";
    public string RelativeFilePath { get; set; } = "";
    public string FileName { get; set; } = "";
    public string Content { get; set; } = "";
}

internal sealed record InterfaceImplementationInfo(string InterfaceName, string ImplementationName);
internal sealed record InheritanceInfo(string BaseTypeName, string DerivedTypeName);
internal sealed record DependencyViolation(string FromProject, string FromLayer, string ToProject, string ToLayer);
internal sealed record DiWrapperCandidateInfo(string ContainingType, string MethodName, string FileName, int LineNumber, string DisplayName);
internal sealed record DiRegistrationInfo(string Kind, string ServiceType, string? ImplementationType, string FileName, int LineNumber, string RawText);
