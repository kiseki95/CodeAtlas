using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class SolutionProjectReaderTests {
    [Fact]
    public void Read_ClassicSolutionReturnsDistinctCSharpProjectsWithExistenceAndStableOrder() {
        var root = CreateDirectory();
        try {
            CreateProjectFile(root, "Alpha", "Alpha.csproj");
            var solutionPath = Path.Combine(root, "Sample.sln");
            File.WriteAllText(solutionPath, """
                Microsoft Visual Studio Solution File, Format Version 12.00
                Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Zulu", "Zulu\Zulu.csproj", "{11111111-1111-1111-1111-111111111111}"
                EndProject
                Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Alpha", "Alpha\Alpha.csproj", "{22222222-2222-2222-2222-222222222222}"
                EndProject
                Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Alpha duplicate", "Alpha\Alpha.csproj", "{33333333-3333-3333-3333-333333333333}"
                EndProject
                Project("{930C7802-8A8C-48F9-8165-68863BCCD9DD}") = "Installer", "Installer\Installer.wixproj", "{44444444-4444-4444-4444-444444444444}"
                EndProject
                Global
                EndGlobal
                """);

            var entries = new SolutionProjectReader().Read(solutionPath);

            Assert.Equal(["Alpha", "Zulu"], entries.Select(entry => entry.ProjectName));
            Assert.True(entries[0].Exists);
            Assert.False(entries[1].Exists);
            Assert.Equal(Path.GetFullPath(Path.Combine(root, "Alpha", "Alpha.csproj")), entries[0].ProjectPath);
            Assert.Equal("Alpha\\Alpha.csproj", entries[0].RelativeProjectPath);
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Read_XmlSolutionSupportsDisplayNameNameFallbackAndNamespaceAgnosticAttributes() {
        var root = CreateDirectory();
        try {
            CreateProjectFile(root, "Alpha", "Alpha.csproj");
            CreateProjectFile(root, "Beta", "Beta.csproj");
            CreateProjectFile(root, "Gamma", "Gamma.csproj");
            var solutionPath = Path.Combine(root, "Sample.slnx");
            File.WriteAllText(solutionPath, """
                <Solution xmlns:x="urn:test">
                  <Project Path="Gamma/Gamma.csproj" DisplayName="Gamma display" />
                  <Project Path="Beta/Beta.csproj" Name="Beta name" />
                  <Project x:Path="Alpha/Alpha.csproj" />
                  <Project Path="Installer/Installer.wixproj" />
                  <Project DisplayName="Missing path" />
                </Solution>
                """);

            var entries = new SolutionProjectReader().Read(solutionPath);

            Assert.Equal(["Alpha", "Beta name", "Gamma display"], entries.Select(entry => entry.ProjectName));
            Assert.All(entries, entry => Assert.True(entry.Exists));
        } finally {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void Read_RejectsMissingUnsupportedAndMalformedSolutionFiles() {
        var root = CreateDirectory();
        try {
            var unsupportedPath = Path.Combine(root, "Sample.txt");
            File.WriteAllText(unsupportedPath, "text");
            var malformedPath = Path.Combine(root, "Malformed.slnx");
            File.WriteAllText(malformedPath, "<Solution><Project></Solution>");
            var reader = new SolutionProjectReader();

            Assert.Throws<InvalidOperationException>(() => reader.Read(""));
            Assert.Throws<FileNotFoundException>(() => reader.Read(Path.Combine(root, "Missing.sln")));
            Assert.Throws<InvalidOperationException>(() => reader.Read(unsupportedPath));
            Assert.Throws<InvalidOperationException>(() => reader.Read(malformedPath));
        } finally {
            DeleteDirectory(root);
        }
    }

    private static void CreateProjectFile(string root, string projectDirectory, string fileName) {
        var directory = Path.Combine(root, projectDirectory);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, fileName), "<Project />");
    }

    private static string CreateDirectory() {
        var path = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path) {
        if (Directory.Exists(path)) {
            Directory.Delete(path, true);
        }
    }
}
