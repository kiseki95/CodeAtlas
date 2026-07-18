using System.Text;
using System.Text.Json;
using TokenAwareDictionaryCompression.Planning;

namespace CodeAtlas.Core.OutputCompression;

internal static class CompressionArtifactWriter {
    private static readonly JsonSerializerOptions JsonOptions = new() {
        WriteIndented = true
    };

    public static async Task<string> WriteReadmeAsync(
        string compressedDirectory,
        OutputCompressionManifest manifest,
        CancellationToken cancellationToken) {
        var builder = new StringBuilder();

        builder.AppendLine("# CodeAtlas Token-Compressed Output");
        builder.AppendLine();
        builder.AppendLine(
            "C# fenced code blocks and the Namespace/Class dependency-map sections may contain aliases defined in `00_compression-dictionary.txt`.");
        builder.AppendLine(
            "Interpret each alias token as the exact original value after the tab character.");
        builder.AppendLine(
            "Other Markdown content is copied without token-dictionary replacement.");
        builder.AppendLine();
        builder.AppendLine("## Statistics");
        builder.AppendLine();
        builder.AppendLine($"- C# blocks: {manifest.CSharpBlockCount}");
        builder.AppendLine(
            $"- Dependency-map sections: {manifest.DependencyMapBlockCount}");
        builder.AppendLine($"- Dictionary entries: {manifest.DictionaryEntryCount}");
        builder.AppendLine($"- Estimated original tokens: {manifest.OriginalTokenCount}");
        builder.AppendLine($"- Estimated compressed tokens: {manifest.CompressedTokenCount}");
        builder.AppendLine($"- Estimated saved tokens: {manifest.SavedTokenCount}");
        builder.AppendLine($"- Estimated savings ratio: {manifest.SavingsRatio:P2}");

        var path = Path.Combine(
            compressedDirectory,
            "00_README_TOKEN_COMPRESSION.md");

        await File.WriteAllTextAsync(
            path,
            builder.ToString(),
            new UTF8Encoding(false),
            cancellationToken);

        return path;
    }

    public static async Task<string> WriteDictionaryAsync(
        string compressedDirectory,
        CompressionPlan plan,
        CancellationToken cancellationToken) {
        var builder = new StringBuilder();

        builder.AppendLine(
            "# In C# code blocks and Namespace/Class dependency maps, replace each alias token with the exact value after the tab.");

        foreach (var entry in plan.Entries) {
            builder.Append(entry.Alias);
            builder.Append('\t');
            builder.AppendLine(entry.OriginalValue);
        }

        var path = Path.Combine(
            compressedDirectory,
            "00_compression-dictionary.txt");

        await File.WriteAllTextAsync(
            path,
            builder.ToString(),
            new UTF8Encoding(false),
            cancellationToken);

        return path;
    }

    public static async Task<string> WriteManifestAsync(
        string compressedDirectory,
        OutputCompressionManifest manifest,
        CancellationToken cancellationToken) {
        var path = Path.Combine(
            compressedDirectory,
            "compression-manifest.json");

        await using var stream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await JsonSerializer.SerializeAsync(
            stream,
            manifest,
            JsonOptions,
            cancellationToken);

        await stream.FlushAsync(cancellationToken);
        return path;
    }
}
