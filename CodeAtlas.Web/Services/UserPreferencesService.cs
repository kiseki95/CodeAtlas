using System.Text.Json;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Web.Services;

public sealed class UserPreferencesService {
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CodeAtlas",
        "web-settings.json");

    public async Task<UserPreferences> LoadAsync() {
        try {
            if (File.Exists(_settingsPath)) {
                await using var stream = File.OpenRead(_settingsPath);
                return await JsonSerializer.DeserializeAsync<UserPreferences>(stream)
                    ?? new UserPreferences();
            }
        } catch (JsonException) {
            // Invalid preferences must not prevent analysis.
        } catch (IOException) {
            // Preferences are optional.
        }

        return new UserPreferences();
    }

    public async Task SaveAsync(UserPreferences preferences) {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            await using var stream = File.Create(_settingsPath);
            await JsonSerializer.SerializeAsync(stream, preferences, new JsonSerializerOptions { WriteIndented = true });
        } catch (IOException) {
            // Preferences must not block UI operations or analysis.
        } catch (UnauthorizedAccessException) {
            // Windows service accounts may not have a writable profile.
        }
    }
}

public sealed class UserPreferences {
    public string SolutionPath { get; set; } = "";
    public List<string> RecentSolutionPaths { get; set; } = [];
    public string OutputDirectory { get; set; } = "";
    public bool UseGitIgnore { get; set; } = true;
    public bool MaskSecrets { get; set; } = true;
    public bool IncludeFormDesignerFiles { get; set; }
    public bool EnableTokenCompression { get; set; } = true;
    public int TargetModel { get; set; } = (int)OpenAiTargetModel.Gpt55;
    public int OutputDetailMode { get; set; } = (int)MarkdownDetailMode.ReviewOptimized;
    public int MaxCharsPerChunk { get; set; } = 120_000;
    public int ZipOutputMode { get; set; }
}
