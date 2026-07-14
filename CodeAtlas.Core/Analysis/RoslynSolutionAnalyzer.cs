using Microsoft.CodeAnalysis;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis.Builders;
using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis;

internal sealed class RoslynCodeAtlas {
    private readonly Solution _solution;
    private readonly string _solutionPath;
    private readonly string _solutionDir;
    private readonly AnalyzerOptions _options;
    private readonly GitIgnoreMatcher _gitIgnoreMatcher;
    private readonly DocumentAnalysisRunner _documentRunner;
    private readonly ProjectAnalysisAggregator _projectAggregator;
    private readonly ProjectAnalysisRunner _projectRunner;
    private readonly FileInclusionService _fileService;

    public RoslynCodeAtlas(Solution solution, string solutionPath, AnalyzerOptions options) {
        _solution = solution;
        _solutionPath = solutionPath;
        _solutionDir = Path.GetDirectoryName(solutionPath)
            ?? throw new InvalidOperationException("ソリューションディレクトリを取得できない。");
        _options = options;
        _gitIgnoreMatcher = GitIgnoreMatcher.Load(
            Path.Combine(_solutionDir, ".gitignore"),
            _solutionDir,
            options.UseGitIgnore);

        _documentRunner = new DocumentAnalysisRunner(options);
        _projectAggregator = new ProjectAnalysisAggregator();
        _fileService = new FileInclusionService(_solutionDir, _options, _gitIgnoreMatcher);
        _projectRunner = new ProjectAnalysisRunner(_solution, _options, _fileService, _documentRunner, _projectAggregator);

    }

    public async Task<SolutionAnalysisResult> AnalyzeAsync(IAnalysisProgress? progress = null, CancellationToken cancellationToken = default) {
        var result = new SolutionAnalysisResult {
            SolutionName = Path.GetFileName(_solutionPath),
            SolutionPath = _solutionPath
        };

        if (_fileService.ShouldIncludeFile(_solutionPath)) {
            result.SolutionLevelFiles.Add(_fileService.CreateNonCodeFileResult(_solutionPath));
        }

        var projects = ProjectSelectionService.SelectProjects(_solution, _options);

        if (projects.Count == 0) {
            throw new InvalidOperationException("解析対象プロジェクトがありません。");
        }

        var totalProjects = projects.Count;
        var processedProjects = 0;

        var maxDegree = Math.Max(1, _options.MaxDegreeOfParallelism);
        using var throttler = new SemaphoreSlim(maxDegree);

        var tasks = projects.Select(async project =>
        {
            await throttler.WaitAsync(cancellationToken);
            try {
                var started = Interlocked.Increment(ref processedProjects);

                ReportProjectProgress(
                    progress,
                    "プロジェクト解析中",
                    project.Name,
                    started - 1,
                    totalProjects);

                var projectResult = await _projectRunner.AnalyzeAsync(project, cancellationToken);

                ReportProjectProgress(
                    progress,
                    "プロジェクト解析完了",
                    project.Name,
                    started,
                    totalProjects);

                return projectResult;
            } finally {
                throttler.Release();
            }
        }).ToList();

        var projectResults = await Task.WhenAll(tasks);

        foreach (var projectResult in projectResults
                     .Where(x => x is not null)
                     .OrderBy(x => x!.ProjectName, StringComparer.Ordinal)) {
            result.Projects.Add(projectResult!);
        }

        result.DependencyViolations.AddRange(
            Layering.ValidateProjectDependencies(result.Projects, _options.LayerRules));

        return result;
    }

    private static void ReportProjectProgress(IAnalysisProgress? progress, string phase, string projectName, int processedProjects, int totalProjects) {
        const int startPercent = 25;
        const int endPercent = 85;

        var percent = totalProjects == 0
            ? startPercent
            : startPercent + (int)(processedProjects * (endPercent - startPercent) / (double)totalProjects);

        progress?.Report(
            $"{phase} ({Math.Min(processedProjects, totalProjects)}/{totalProjects}) : {projectName}",
            percent);
    }
}