namespace CodeAtlas.Core.Models;

public sealed record SolutionProjectEntry(string ProjectName, string ProjectPath, string RelativeProjectPath, bool Exists);
