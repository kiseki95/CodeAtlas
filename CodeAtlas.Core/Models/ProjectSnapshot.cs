namespace CodeAtlas.Core.Models;

public sealed class ProjectSnapshot {
    public string ProjectName { get; set; } = "";
    public string ProjectPath { get; set; } = "";
    public string RelativeProjectPath { get; set; } = "";
    public List<string> ProjectReferences { get; set; } = [];
}
