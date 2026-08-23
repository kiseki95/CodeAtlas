using System.Diagnostics;
using System.IO.Compression;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Export;
using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;

namespace CodeAtlas.Core.Tests.Services;

public sealed class AnalyzerApplicationServiceIntegrationTests {
    [Fact]
    public async Task RunAsync_MinimalSolutionAnalyzesRealDocumentsAndPublishesCompleteArtifactSet() {
        var root = CreateDirectory();
        try {
            var solutionPath = CreateMinimalSolution(root);
            await RestoreProjectAsync(Path.Combine(root, "Sample", "Sample.csproj"));
            var outputDirectory = Path.Combine(root, "output");
            var logger = new RecordingLogger();
            var progress = new RecordingProgress();
            var request = new AnalyzerRunRequest {
                SolutionPath = solutionPath,
                OutputDirectory = outputDirectory,
                UseGitIgnore = false,
                MaskSecrets = true,
                IncludeFormDesignerFiles = true,
                EnableAnalysisCache = false,
                EnableTokenCompression = false,
                OutputDetailMode = MarkdownDetailMode.Full,
                ZipOutputMode = ZipOutputMode.SingleArchive,
                SnapshotDiffMode = SnapshotDiffMode.None
            };

            var result = await new AnalyzerApplicationService().RunAsync(request, logger, progress);

            Assert.Equal(1, result.ProjectCount);
            Assert.True(result.AnalyzedFileCount >= 2, $"AnalyzedFileCount={result.AnalyzedFileCount}");
            Assert.Equal(OutputLayout.GetMarkdownDirectory(outputDirectory), result.MarkdownDirectory);
            Assert.Equal(OutputLayout.GetMetadataDirectory(outputDirectory), result.MetadataDirectory);
            Assert.Equal(OutputLayout.GetArchivesDirectory(outputDirectory), result.ArchivesDirectory);
            Assert.False(result.IsTokenCompressed);
            Assert.NotEmpty(result.ExportedMarkdownPaths);
            Assert.All(result.ExportedMarkdownPaths, path => Assert.True(File.Exists(path), path));
            Assert.Contains(result.ExportedMarkdownPaths, path => Path.GetFileName(path) == "00_solution-overview.md");
            var projectMarkdownPath = result.ExportedMarkdownPaths.Single(path => Path.GetFileName(path) == "01_Sample.md");
            var projectMarkdown = await File.ReadAllTextAsync(projectMarkdownPath);
            Assert.Contains("FormMain.Designer.cs", projectMarkdown);
            Assert.Contains("DesignerComponent", projectMarkdown);
            Assert.Contains("<MASKED:PASSWORD>", projectMarkdown);
            Assert.DoesNotContain("SERVICE_PASSWORD", projectMarkdown);
            Assert.NotEmpty(result.ExportedMetadataPaths);
            Assert.All(result.ExportedMetadataPaths, path => Assert.True(File.Exists(path), path));
            Assert.NotNull(result.ZipArchivePath);
            Assert.True(File.Exists(result.ZipArchivePath));
            using var archive = ZipFile.OpenRead(result.ZipArchivePath);
            Assert.Contains(archive.Entries, entry => entry.FullName.StartsWith(OutputLayout.GetRelativeMarkdownDirectory() + "/", StringComparison.Ordinal));
            Assert.Contains(archive.Entries, entry => entry.FullName.StartsWith(OutputLayout.MetadataDirectoryName + "/", StringComparison.Ordinal));
            Assert.Contains("Analyzing...", logger.Information);
            Assert.Contains("Done.", logger.Information);
            Assert.Contains(progress.Entries, entry => entry.Percent == 100);
            Assert.InRange(progress.Entries.Max(entry => entry.Percent), 100, 100);
        } finally {
            DeleteDirectory(root);
        }
    }

    private static string CreateMinimalSolution(string root) {
        var projectDirectory = Path.Combine(root, "Sample");
        Directory.CreateDirectory(projectDirectory);
        File.WriteAllText(Path.Combine(projectDirectory, "Sample.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(projectDirectory, "FormMain.cs"), """
            namespace Sample;
            public partial class FormMain {
                public void Connect() {
                    var password = "SERVICE_PASSWORD";
                    if (password.Length == 0) throw new InvalidOperationException();
                }
            }
            """);
        File.WriteAllText(Path.Combine(projectDirectory, "FormMain.Designer.cs"), """
            namespace Sample;
            public partial class FormMain {
                private sealed class DesignerComponent { }
            }
            """);
        var solutionPath = Path.Combine(root, "Sample.sln");
        File.WriteAllText(solutionPath, """
            Microsoft Visual Studio Solution File, Format Version 12.00
            # Visual Studio Version 17
            VisualStudioVersion = 17.0.31903.59
            MinimumVisualStudioVersion = 10.0.40219.1
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Sample", "Sample\Sample.csproj", "{11111111-1111-1111-1111-111111111111}"
            EndProject
            Global
                GlobalSection(SolutionConfigurationPlatforms) = preSolution
                    Debug|Any CPU = Debug|Any CPU
                    Release|Any CPU = Release|Any CPU
                EndGlobalSection
                GlobalSection(ProjectConfigurationPlatforms) = postSolution
                    {11111111-1111-1111-1111-111111111111}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
                    {11111111-1111-1111-1111-111111111111}.Debug|Any CPU.Build.0 = Debug|Any CPU
                    {11111111-1111-1111-1111-111111111111}.Release|Any CPU.ActiveCfg = Release|Any CPU
                    {11111111-1111-1111-1111-111111111111}.Release|Any CPU.Build.0 = Release|Any CPU
                EndGlobalSection
            EndGlobal
            """);
        return solutionPath;
    }

    private static async Task RestoreProjectAsync(string projectPath) {
        using var process = Process.Start(new ProcessStartInfo {
            FileName = "dotnet",
            Arguments = $"restore \"{projectPath}\" --nologo",
            WorkingDirectory = Path.GetDirectoryName(projectPath)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("dotnet restoreを開始できませんでした。");
        var standardOutput = await process.StandardOutput.ReadToEndAsync();
        var standardError = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, $"dotnet restore failed.{Environment.NewLine}{standardOutput}{Environment.NewLine}{standardError}");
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

    private sealed class RecordingLogger : IAnalysisLogger {
        public List<string> Information { get; } = [];
        public List<string> Warnings { get; } = [];
        public List<string> Errors { get; } = [];
        public void Info(string message) => Information.Add(message);
        public void Warn(string message) => Warnings.Add(message);
        public void Error(string message) => Errors.Add(message);
    }

    private sealed class RecordingProgress : IAnalysisProgress {
        private readonly object _sync = new();
        public List<(string Message, int Percent)> Entries { get; } = [];
        public void Report(string message, int percent) {
            lock (_sync) {
                Entries.Add((message, percent));
            }
        }
    }
}
