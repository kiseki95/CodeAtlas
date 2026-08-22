using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class AnalyzerRunRequestValidatorTests {
    [Fact]
    public void Validate_AcceptsBoundaryValuesAndSpecifiedSnapshot() {
        var root = CreateDirectory();
        try {
            var request = CreateValidRequest(root);
            var snapshotPath = Path.Combine(root, "baseline.json");
            File.WriteAllText(snapshotPath, "{}");
            request.ProjectExportScope = ProjectExportScope.SelectedProjects;
            request.SelectedProjectPaths = [Path.Combine(root, "Sample.csproj")];
            request.SnapshotDiffMode = SnapshotDiffMode.AgainstSpecifiedSnapshot;
            request.BaselineSnapshotPath = snapshotPath;
            request.MaxCharsPerChunk = 1;
            request.ReviewFullSourceRiskThreshold = 0;
            request.CompressionMinimumOccurrenceCount = 2;
            request.CompressionMinimumEntryTokenSavings = 1;
            request.CompressionMinimumTotalTokenSavings = 0;
            request.CompressionMinimumSavingsRatio = 1;

            AnalyzerRunRequestValidator.Validate(request);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Validate_RejectsInvalidRequiredPathsModesAndNumericRanges() {
        var root = CreateDirectory();
        try {
            Assert.Throws<ArgumentNullException>(() => AnalyzerRunRequestValidator.Validate(null!));
            AssertInvalid(root, request => request.SolutionPath = "");
            AssertInvalid(root, request => request.SolutionPath = Path.Combine(root, "missing.sln"), typeof(FileNotFoundException));
            var unsupportedPath = Path.Combine(root, "Sample.txt");
            File.WriteAllText(unsupportedPath, "unsupported");
            AssertInvalid(root, request => request.SolutionPath = unsupportedPath);
            AssertInvalid(root, request => request.OutputDirectory = "");
            AssertInvalid(root, request => request.ProjectExportScope = ProjectExportScope.SelectedProjects);
            AssertInvalid(root, request => request.MaxCharsPerChunk = 0);
            AssertInvalid(root, request => request.OutputDetailMode = (MarkdownDetailMode)999);
            AssertInvalid(root, request => request.TargetModel = (OpenAiTargetModel)999);
            AssertInvalid(root, request => request.ReviewFullSourceRiskThreshold = -1);
            AssertInvalid(root, request => request.SnapshotDiffMode = SnapshotDiffMode.AgainstSpecifiedSnapshot);
            AssertInvalid(root, request => {
                request.SnapshotDiffMode = SnapshotDiffMode.AgainstSpecifiedSnapshot;
                request.BaselineSnapshotPath = Path.Combine(root, "missing.json");
            }, typeof(FileNotFoundException));
            AssertInvalid(root, request => request.CompressionMinimumOccurrenceCount = 1);
            AssertInvalid(root, request => request.CompressionMinimumEntryTokenSavings = 0);
            AssertInvalid(root, request => request.CompressionMinimumTotalTokenSavings = -1);
            AssertInvalid(root, request => request.CompressionMinimumSavingsRatio = -0.01);
            AssertInvalid(root, request => request.CompressionMinimumSavingsRatio = 1.01);
        } finally {
            DeleteDirectory(root);
        }
    }

    private static void AssertInvalid(string root, Action<AnalyzerRunRequest> mutate, Type? exceptionType = null) {
        var request = CreateValidRequest(root);
        mutate(request);
        var exception = Record.Exception(() => AnalyzerRunRequestValidator.Validate(request));
        Assert.NotNull(exception);
        Assert.IsType(exceptionType ?? typeof(InvalidOperationException), exception);
    }

    private static AnalyzerRunRequest CreateValidRequest(string root) {
        var solutionPath = Path.Combine(root, "Sample.sln");
        if (!File.Exists(solutionPath)) {
            File.WriteAllText(solutionPath, "");
        }

        return new AnalyzerRunRequest { SolutionPath = solutionPath, OutputDirectory = Path.Combine(root, "output") };
    }

    private static string CreateDirectory() {
        var path = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path) {
        if (Directory.Exists(path)) {
            Directory.Delete(path, true);
        }
    }
}
