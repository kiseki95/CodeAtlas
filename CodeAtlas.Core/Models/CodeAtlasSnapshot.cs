namespace CodeAtlas.Core.Models;

public sealed class CodeAtlasSnapshot {
    public int SchemaVersion { get; set; } = 1;
    public string ToolName { get; set; } = "CodeAtlas";
    public string SolutionName { get; set; } = "";
    public string SolutionPath { get; set; } = "";
    public DateTimeOffset GeneratedAt { get; set; }

    public string ProjectExportScope { get; set; } = "";
    public bool IncludeReferencedProjects { get; set; }

    public List<ProjectSnapshot> Projects { get; set; } = [];
    public List<FileSnapshot> Files { get; set; } = [];
}
