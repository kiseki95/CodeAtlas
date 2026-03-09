using CodeAtlas.Core.Abstractions;

namespace CodeAtlas.WinForms.Services;

internal sealed class UiProgress : IAnalysisProgress {
    private readonly Action<string, int> _update;

    public UiProgress(Action<string, int> update) {
        _update = update;
    }

    public void Report(string message, int percent) {
        _update(message, percent);
    }
}