namespace CodeAtlas.Web.Models;

public sealed class ProjectSelectionItem
{
    public required string ProjectName { get; init; }
    public required string ProjectPath { get; init; }
    public required string RelativeProjectPath { get; init; }
    public required bool Exists { get; init; }
    public bool Selected { get; set; }

    public string DisplayText =>
        $"{ProjectName} ({RelativeProjectPath.Replace('\\', '/')}){(Exists ? "" : " [missing]")}";
}
