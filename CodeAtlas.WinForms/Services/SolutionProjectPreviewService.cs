using CodeAtlas.WinForms.Models;
using System.Text.RegularExpressions;

namespace CodeAtlas.WinForms.Services;

internal sealed class SolutionProjectPreviewService {
    private static readonly Regex ProjectLineRegex = new(
        "^Project\\(\"(?<typeGuid>[^\"]+)\"\\)\\s*=\\s*\"(?<name>[^\"]+)\",\\s*\"(?<path>[^\"]+)\",\\s*\"(?<projectGuid>[^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public IReadOnlyList<ProjectSelectionItem> LoadProjects(string solutionPath) {
        if (string.IsNullOrWhiteSpace(solutionPath)) {
            throw new InvalidOperationException("ソリューションファイルを指定してください。");
        }

        solutionPath = Path.GetFullPath(solutionPath);
        if (!File.Exists(solutionPath)) {
            throw new FileNotFoundException("ソリューションファイルが見つかりません。", solutionPath);
        }

        var solutionDir = Path.GetDirectoryName(solutionPath)
            ?? throw new InvalidOperationException("ソリューションディレクトリを取得できません。");

        var projects = new List<ProjectSelectionItem>();

        foreach (var rawLine in File.ReadLines(solutionPath)) {
            var line = rawLine.Trim();
            var match = ProjectLineRegex.Match(line);
            if (!match.Success) {
                continue;
            }

            var relativePath = match.Groups["path"].Value;
            if (!relativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            var projectPath = Path.GetFullPath(Path.Combine(solutionDir, relativePath));

            projects.Add(new ProjectSelectionItem {
                ProjectName = match.Groups["name"].Value,
                ProjectPath = projectPath,
                RelativeProjectPath = relativePath,
                Exists = File.Exists(projectPath)
            });
        }

        return projects.OrderBy(x => x.ProjectName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.RelativeProjectPath, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}