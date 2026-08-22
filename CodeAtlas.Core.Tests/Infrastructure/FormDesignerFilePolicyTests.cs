using CodeAtlas.Core.Infrastructure;

namespace CodeAtlas.Core.Tests.Infrastructure;

public sealed class FormDesignerFilePolicyTests {
    [Fact]
    public void ShouldOverrideExclusion_OnlyIncludesDesignerWhenEnabledAndMainFormExists() {
        var root = CreateDirectory();
        try {
            var formPath = Path.Combine(root, "FormMain.cs");
            var designerPath = Path.Combine(root, "FormMain.Designer.cs");
            File.WriteAllText(formPath, "partial class FormMain { }");

            Assert.True(FormDesignerFilePolicy.ShouldOverrideExclusion(designerPath, includeFormDesignerFiles: true));
            Assert.False(FormDesignerFilePolicy.ShouldOverrideExclusion(designerPath, includeFormDesignerFiles: false));
            Assert.False(FormDesignerFilePolicy.ShouldOverrideExclusion(Path.Combine(root, "Other.Designer.cs"), includeFormDesignerFiles: true));
            Assert.False(FormDesignerFilePolicy.ShouldOverrideExclusion(formPath, includeFormDesignerFiles: true));
            Assert.True(FormDesignerFilePolicy.ShouldOverrideExclusion(Path.Combine(root, "FORMMAIN.DESIGNER.CS"), includeFormDesignerFiles: true));
        } finally {
            DeleteDirectory(root);
        }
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
