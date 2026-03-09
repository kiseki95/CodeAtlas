namespace CodeAtlas.Core.Abstractions;

public interface IAnalysisProgress {
    void Report(string message, int percent);
}