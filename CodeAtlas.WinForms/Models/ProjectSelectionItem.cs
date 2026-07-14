namespace CodeAtlas.WinForms.Models;

internal sealed class ProjectSelectionItem {
    public required string ProjectName { get; init; }
    public required string ProjectPath { get; init; }
    public required string RelativeProjectPath { get; init; }
    public required bool Exists { get; init; }

    public string DisplayText {
        get {
            var suffix = Exists ? "" : "  [missing]";
            return $"{ProjectName} ({Normalize(RelativeProjectPath)}){suffix}";
        }
    }

    public override string ToString() => DisplayText;

    private static string Normalize(string path) => path.Replace('\\', '/');
}
