using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;

if (args.Length == 0) {
    Console.Error.WriteLine("使い方: CodeAtlas.Cli <solution-file> [output-dir] [review-requirements-file] [auto|full|diff]");
    return 1;
}

var solutionPath = args[0];

var outputDirectory = args.Length >= 2 ? args[1] : Path.Combine(Directory.GetCurrentDirectory(), "_llm_dump");

var additionalReviewRequirements = args.Length >= 3 && !string.IsNullOrWhiteSpace(args[2]) ? File.ReadAllText(args[2]) : null;

var modeText = args.Length >= 4 ? args[3] : "auto";

var latestSnapshotPath = Path.Combine(Path.GetFullPath(outputDirectory), "metadata", "CodeAtlas.snapshot.latest.json");

var snapshotDiffMode = modeText.ToLowerInvariant() switch {
    "full" => SnapshotDiffMode.None,
    "diff" => SnapshotDiffMode.AgainstPreviousOutput,
    "auto" => File.Exists(latestSnapshotPath) ? SnapshotDiffMode.AgainstPreviousOutput : SnapshotDiffMode.None,
    _ => throw new InvalidOperationException("出力モードは auto / full / diff のいずれかを指定してください。")
};

var request = new AnalyzerRunRequest {
    SolutionPath = solutionPath,
    OutputDirectory = outputDirectory,
    AdditionalReviewRequirements = additionalReviewRequirements,
    SnapshotDiffMode = snapshotDiffMode,
    IncludeChangedFileContent = true,
    IncludeDeletedFileEntries = true,
    RequireBaselineSnapshot = snapshotDiffMode != SnapshotDiffMode.None
};

var service = new AnalyzerApplicationService();
var logger = new ConsoleAnalysisLogger();

try {
    logger.Info(snapshotDiffMode == SnapshotDiffMode.None ? "通常出力を実行します。" : "前回スナップショットとの差分出力を実行します。");

    var result = await service.RunAsync(request, logger);

    if (!string.IsNullOrWhiteSpace(result.ZipArchivePath)) {
        logger.Info($"ZIP: {result.ZipArchivePath}");
    }

    logger.Info($"Metadata: {result.MetadataDirectory}");

    if (snapshotDiffMode != SnapshotDiffMode.None) {
        logger.Info($"DiffReview: {result.DiffReviewDirectory}");
    }

    return 0;
} catch (Exception ex) {
    logger.Error(ex.ToString());
    return 1;
}

internal sealed class ConsoleAnalysisLogger : IAnalysisLogger {
    public void Info(string message) => Console.WriteLine(message);

    public void Warn(string message) => Console.WriteLine("[WARN] " + message);

    public void Error(string message) => Console.Error.WriteLine("[ERROR] " + message);
}