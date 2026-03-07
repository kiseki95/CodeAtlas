using SolutionAnalyzer.Core.Abstractions;

namespace SolutionAnalyzer.WinForms.Services;

internal sealed class UiLogger : IAnalysisLogger {
    private readonly Action<string> _append;

    public UiLogger(Action<string> append) {
        _append = append;
    }

    public void Info(string message) => _append(message);
    public void Warn(string message) => _append("[WARN] " + message);
    public void Error(string message) => _append("[ERROR] " + message);
}