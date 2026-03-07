using SolutionAnalyzer.Core.Abstractions;
using SolutionAnalyzer.Core.Models;
using SolutionAnalyzer.Core.Services;

if (args.Length == 0) {
    Console.Error.WriteLine("使い方: SolutionAnalyzer.Cli <solution-file> [output-dir] [review-requirements-file]");
    return 1;
}

var request = new AnalyzerRunRequest {
    SolutionPath = args[0],
    OutputDirectory = args.Length >= 2
        ? args[1]
        : Path.Combine(Directory.GetCurrentDirectory(), "_llm_dump"),
    ReviewRequirementsFilePath = args.Length >= 3
        ? args[2]
        : null
};

var service = new AnalyzerApplicationService();
var logger = new ConsoleAnalysisLogger();

try {
    await service.RunAsync(request, logger);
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