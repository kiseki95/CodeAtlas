using CodeAtlas.Core.Models;
using CodeAtlas.Core.Snapshot;

namespace CodeAtlas.Core.Export;

internal enum ReviewFileDetail {
    Full,
    Signature,
    ChangedContentReference,
    Summary
}

internal sealed class ReviewExportContext {
    private static readonly HashSet<string> FullContentExtensions = new(StringComparer.OrdinalIgnoreCase) { ".csproj", ".props", ".targets", ".json", ".config" };
    private readonly HashSet<string> _changedFileKeys;

    private ReviewExportContext(bool changedContentExported, IEnumerable<string> changedFileKeys) {
        ChangedContentExported = changedContentExported;
        _changedFileKeys = new HashSet<string>(changedFileKeys, StringComparer.OrdinalIgnoreCase);
    }

    public bool ChangedContentExported { get; }

    public static ReviewExportContext Create(SnapshotDiffResult? snapshotDiff, bool changedContentExported) {
        var changedFileKeys = snapshotDiff?.ChangedFiles
            .Where(file => file.ChangeKind is SnapshotChangeKind.Added or SnapshotChangeKind.Modified)
            .Select(file => CodeAtlasSnapshotComparer.BuildFileKey(file.ProjectName, file.RelativePath)) ?? [];
        return new ReviewExportContext(changedContentExported, changedFileKeys);
    }

    public ReviewFileDetail ClassifyCodeFile(string projectName, CodeFileAnalysisResult file, AnalyzerOptions options) {
        if (!options.IsReviewOptimized) {
            return ReviewFileDetail.Full;
        }

        if (IsChanged(projectName, file.RelativeFilePath)) {
            return ChangedContentExported ? ReviewFileDetail.ChangedContentReference : ReviewFileDetail.Full;
        }

        var requiresFullSource = file.RiskScore >= options.ReviewFullSourceRiskThreshold
            || file.DiRegistrations.Count > 0
            || file.DiWrapperCandidates.Count > 0
            || CSharpReviewSignatureBuilder.IsValidTopLevelProgram(file.SourceCode);
        return requiresFullSource ? ReviewFileDetail.Full : ReviewFileDetail.Signature;
    }

    public ReviewFileDetail ClassifyNonCodeFile(string projectName, NonCodeFileAnalysisResult file, AnalyzerOptions options) {
        if (!options.IsReviewOptimized) {
            return ReviewFileDetail.Full;
        }

        if (IsChanged(projectName, file.RelativeFilePath)) {
            return ChangedContentExported ? ReviewFileDetail.ChangedContentReference : ReviewFileDetail.Full;
        }

        return FullContentExtensions.Contains(Path.GetExtension(file.FilePath)) ? ReviewFileDetail.Full : ReviewFileDetail.Summary;
    }

    private bool IsChanged(string projectName, string relativeFilePath) => _changedFileKeys.Contains(CodeAtlasSnapshotComparer.BuildFileKey(projectName, relativeFilePath));
}
