namespace CodeAtlas.Core;

public static class SolutionFileSupport {
    public const string ClassicExtension = ".sln";
    public const string XmlExtension = ".slnx";
    public static IReadOnlyList<string> Extensions { get; } = [ClassicExtension, XmlExtension];

    public static bool IsSupported(string filePath) {
        var extension = Path.GetExtension(filePath);
        return Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}
