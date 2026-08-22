using CodeAtlas.Core.Models;
using CodeAtlas.Web.Models;

namespace CodeAtlas.Web.Services;

internal static class AnalysisFormMapper {
    public static void Restore(UserPreferences source, AnalysisFormModel destination) {
        destination.SolutionPath = source.SolutionPath;
        destination.OutputDirectory = source.OutputDirectory;
        destination.UseGitIgnore = source.UseGitIgnore;
        destination.MaskSecrets = source.MaskSecrets;
        destination.IncludeFormDesignerFiles = source.IncludeFormDesignerFiles;
        destination.EnableTokenCompression = source.EnableTokenCompression;
        destination.TargetModel = Enum.IsDefined(typeof(OpenAiTargetModel), source.TargetModel) ? (OpenAiTargetModel)source.TargetModel : OpenAiTargetModel.Gpt55;
        destination.OutputDetailMode = Enum.IsDefined(typeof(MarkdownDetailMode), source.OutputDetailMode) ? (MarkdownDetailMode)source.OutputDetailMode : MarkdownDetailMode.ReviewOptimized;
        destination.MaxCharsPerChunk = source.MaxCharsPerChunk > 0 ? source.MaxCharsPerChunk : 120_000;
        destination.ZipOutputMode = Enum.IsDefined(typeof(ZipOutputMode), source.ZipOutputMode) ? (ZipOutputMode)source.ZipOutputMode : ZipOutputMode.None;
    }

    public static UserPreferences CreatePreferences(AnalysisFormModel source, IReadOnlyCollection<string> recentSolutionPaths) => new() {
        SolutionPath = source.SolutionPath,
        RecentSolutionPaths = recentSolutionPaths.ToList(),
        OutputDirectory = source.OutputDirectory,
        UseGitIgnore = source.UseGitIgnore,
        MaskSecrets = source.MaskSecrets,
        IncludeFormDesignerFiles = source.IncludeFormDesignerFiles,
        EnableTokenCompression = source.EnableTokenCompression,
        TargetModel = (int)source.TargetModel,
        OutputDetailMode = (int)source.OutputDetailMode,
        MaxCharsPerChunk = source.MaxCharsPerChunk,
        ZipOutputMode = (int)source.ZipOutputMode
    };
}
