using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Services;

public sealed partial class SolutionProjectReader {
    [GeneratedRegex("^Project\\(\"(?<typeGuid>[^\"]+)\"\\)\\s*=\\s*\"(?<name>[^\"]+)\",\\s*\"(?<path>[^\"]+)\",\\s*\"(?<projectGuid>[^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex ProjectLineRegex();

    public IReadOnlyList<SolutionProjectEntry> Read(string solutionPath) {
        ValidateSolutionPath(solutionPath);
        solutionPath = Path.GetFullPath(solutionPath);
        var solutionDirectory = Path.GetDirectoryName(solutionPath) ?? throw new InvalidOperationException("ソリューションのフォルダーを取得できません。");
        var isXmlSolution = Path.GetExtension(solutionPath).Equals(SolutionFileSupport.XmlExtension, StringComparison.OrdinalIgnoreCase);
        var projectReferences = isXmlSolution ? ReadXmlSolution(solutionPath) : ReadClassicSolution(solutionPath);
        return projectReferences
            .Select(reference => CreateEntry(reference, solutionDirectory))
            .Where(entry => entry is not null)
            .Cast<SolutionProjectEntry>()
            .DistinctBy(entry => entry.ProjectPath, StringComparer.OrdinalIgnoreCase)
            .OrderBy(entry => entry.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.RelativeProjectPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static void ValidateSolutionPath(string solutionPath) {
        if (string.IsNullOrWhiteSpace(solutionPath)) throw new InvalidOperationException("ソリューションファイルを指定してください。");
        if (!File.Exists(solutionPath)) throw new FileNotFoundException("ソリューションファイルが見つかりません。", solutionPath);
        if (!SolutionFileSupport.IsSupported(solutionPath)) throw new InvalidOperationException("プロジェクト一覧を読み取れるのは .sln または .slnx ファイルです。");
    }

    private static IEnumerable<SolutionProjectReference> ReadClassicSolution(string solutionPath) => File.ReadLines(solutionPath)
        .Select(line => ProjectLineRegex().Match(line.Trim()))
        .Where(match => match.Success)
        .Select(match => new SolutionProjectReference(match.Groups["name"].Value, match.Groups["path"].Value));

    private static IEnumerable<SolutionProjectReference> ReadXmlSolution(string solutionPath) {
        try {
            using var stream = File.OpenRead(solutionPath);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            var document = XDocument.Load(reader);
            return document.Descendants()
                .Where(element => element.Name.LocalName == "Project")
                .Select(CreateXmlProjectReference)
                .Where(reference => reference is not null)
                .Cast<SolutionProjectReference>()
                .ToArray();
        } catch (XmlException ex) {
            throw new InvalidOperationException(".slnx ファイルのXML形式が正しくありません。", ex);
        }
    }

    private static SolutionProjectReference? CreateXmlProjectReference(XElement element) {
        var relativePath = GetAttributeValue(element, "Path");
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var projectName = GetAttributeValue(element, "DisplayName") ?? GetAttributeValue(element, "Name") ?? Path.GetFileNameWithoutExtension(relativePath);
        return new SolutionProjectReference(projectName, relativePath);
    }

    private static string? GetAttributeValue(XElement element, string name) => element.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == name)?.Value;

    private static SolutionProjectEntry? CreateEntry(SolutionProjectReference reference, string solutionDirectory) {
        if (!reference.RelativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) return null;
        var projectPath = Path.GetFullPath(Path.Combine(solutionDirectory, reference.RelativePath));
        return new SolutionProjectEntry(reference.ProjectName, projectPath, reference.RelativePath, File.Exists(projectPath));
    }

    private sealed record SolutionProjectReference(string ProjectName, string RelativePath);
}
