namespace CodeAtlas.Core.Infrastructure;

internal static class FormDesignerFilePolicy {
    private const string DesignerFileSuffix = ".Designer.cs";

    public static bool ShouldOverrideExclusion(string fullPath, bool includeFormDesignerFiles) {
        if (!includeFormDesignerFiles || !fullPath.EndsWith(DesignerFileSuffix, StringComparison.OrdinalIgnoreCase)) return false;
        return File.Exists(fullPath[..^DesignerFileSuffix.Length] + ".cs");
    }
}
