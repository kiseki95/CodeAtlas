using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Snapshot;

internal static class CodeAtlasSnapshotBuilder {
    private const string SolutionLevelProjectName = "(solution)";

    public static CodeAtlasSnapshot Build(
        SolutionAnalysisResult result,
        ProjectExportScope projectExportScope,
        bool includeReferencedProjects) {
        var snapshot = new CodeAtlasSnapshot {
            SolutionName = result.SolutionName,
            SolutionPath = result.SolutionPath,
            GeneratedAt = DateTimeOffset.Now,
            ProjectExportScope = projectExportScope.ToString(),
            IncludeReferencedProjects = includeReferencedProjects
        };

        foreach (var file in result.SolutionLevelFiles
                     .OrderBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
            snapshot.Files.Add(BuildFileSnapshot(
                file.FilePath,
                file.RelativeFilePath,
                SolutionLevelProjectName,
                file.Content,
                isCodeFile: false));
        }

        foreach (var project in result.Projects
                     .OrderBy(x => x.ProjectName, StringComparer.Ordinal)) {
            snapshot.Projects.Add(new ProjectSnapshot {
                ProjectName = project.ProjectName,
                ProjectPath = project.ProjectPath,
                RelativeProjectPath = Normalize(project.RelativeProjectPath),
                ProjectReferences = project.ProjectReferences
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToList()
            });

            foreach (var file in project.CodeFiles
                         .OrderBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
                snapshot.Files.Add(BuildFileSnapshot(
                    file.FilePath,
                    file.RelativeFilePath,
                    project.ProjectName,
                    file.SourceCode,
                    isCodeFile: true));
            }

            foreach (var file in project.NonCodeFiles
                         .OrderBy(x => x.RelativeFilePath, StringComparer.Ordinal)) {
                snapshot.Files.Add(BuildFileSnapshot(
                    file.FilePath,
                    file.RelativeFilePath,
                    project.ProjectName,
                    file.Content,
                    isCodeFile: false));
            }
        }

        return snapshot;
    }

    private static FileSnapshot BuildFileSnapshot(
        string filePath,
        string relativePath,
        string projectName,
        string content,
        bool isCodeFile) {
        var fullPath = Path.GetFullPath(filePath);
        var lastWriteTimeUtc = File.Exists(fullPath)
            ? File.GetLastWriteTimeUtc(fullPath)
            : DateTime.MinValue;

        return new FileSnapshot {
            RelativePath = Normalize(relativePath),
            FullPath = fullPath,
            ProjectName = projectName,
            ContentHash = SnapshotHashService.ComputeSha256(content),
            Length = content.Length,
            LastWriteTimeUtc = lastWriteTimeUtc,
            IsCodeFile = isCodeFile
        };
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
