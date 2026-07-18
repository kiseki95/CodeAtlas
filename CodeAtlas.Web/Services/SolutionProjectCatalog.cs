using System.Text.RegularExpressions;
using CodeAtlas.Web.Models;

namespace CodeAtlas.Web.Services;

public sealed partial class SolutionProjectCatalog
{
    [GeneratedRegex("^Project\\(\"(?<typeGuid>[^\"]+)\"\\)\\s*=\\s*\"(?<name>[^\"]+)\",\\s*\"(?<path>[^\"]+)\",\\s*\"(?<projectGuid>[^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex ProjectLineRegex();

    public IReadOnlyList<ProjectSelectionItem> Load(string solutionPath)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new InvalidOperationException("ソリューションファイルを指定してください。");
        }

        solutionPath = Path.GetFullPath(solutionPath);
        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException("ソリューションファイルが見つかりません。", solutionPath);
        }

        var solutionDirectory = Path.GetDirectoryName(solutionPath)
            ?? throw new InvalidOperationException("ソリューションのフォルダーを取得できません。");

        return File.ReadLines(solutionPath)
            .Select(line => ProjectLineRegex().Match(line.Trim()))
            .Where(match => match.Success)
            .Select(match => CreateItem(match, solutionDirectory))
            .Where(item => item is not null)
            .Cast<ProjectSelectionItem>()
            .OrderBy(item => item.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.RelativeProjectPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static ProjectSelectionItem? CreateItem(Match match, string solutionDirectory)
    {
        var relativePath = match.Groups["path"].Value;
        if (!relativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var projectPath = Path.GetFullPath(Path.Combine(solutionDirectory, relativePath));
        var exists = File.Exists(projectPath);

        return new ProjectSelectionItem
        {
            ProjectName = match.Groups["name"].Value,
            ProjectPath = projectPath,
            RelativeProjectPath = relativePath,
            Exists = exists,
            Selected = exists
        };
    }
}
