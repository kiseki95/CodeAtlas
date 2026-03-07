namespace SolutionAnalyzer.Core.Abstractions;

public interface IAnalysisLogger {
    void Info(string message);
    void Warn(string message);
    void Error(string message);
}