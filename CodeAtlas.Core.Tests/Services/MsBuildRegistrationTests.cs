using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class MsBuildRegistrationTests : IDisposable {
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CodeAtlas.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void FindLatestSdkPath_SelectsLatestSemanticVersionContainingMsBuild() {
        CreateSdk("8.0.412", includeMsBuild: true);
        var expected = CreateSdk("10.0.301", includeMsBuild: true);
        CreateSdk("11.0.100", includeMsBuild: false);

        var actual = MsBuildRegistration.FindLatestSdkPath(_root);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FindLatestSdkPath_ReturnsNullWhenSdkDirectoryDoesNotExist() => Assert.Null(MsBuildRegistration.FindLatestSdkPath(_root));

    public void Dispose() {
        if (Directory.Exists(_root)) {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string CreateSdk(string version, bool includeMsBuild) {
        var path = Path.Combine(_root, "sdk", version);
        Directory.CreateDirectory(path);
        if (includeMsBuild) {
            File.WriteAllText(Path.Combine(path, "MSBuild.dll"), string.Empty);
        }

        return path;
    }
}
