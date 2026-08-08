using Microsoft.CodeAnalysis;
using CodeAtlas.Core.Abstractions;
using CodeAtlas.Core.Analysis.Builders;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Analysis.Orchestration;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis;

internal sealed class RoslynCodeAtlas {
    private readonly Solution _solution;
    private readonly string _solutionPath;
    private readonly AnalyzerOptions _options;
    private readonly ProjectAnalysisRunner _projectRunner;
    private readonly FileInclusionService _fileService;

    public RoslynCodeAtlas(Solution solution, string solutionPath, AnalyzerOptions options, FileAnalysisCache analysisCache) {
        _solution = solution;
        _solutionPath = solutionPath;
        var solutionDirectory = Path.GetDirectoryName(solutionPath) ?? throw new InvalidOperationException("ソリューションディレクトリを取得できない。");
        _options = options;
        var gitIgnoreMatcher = GitIgnoreMatcher.Load(Path.Combine(solutionDirectory, ".gitignore"), solutionDirectory, options.UseGitIgnore);
        var documentRunner = new DocumentAnalysisRunner();
        var projectAggregator = new ProjectAnalysisAggregator();
        _fileService = new FileInclusionService(solutionDirectory, options, gitIgnoreMatcher);
        _projectRunner = new ProjectAnalysisRunner(solution, options, _fileService, documentRunner, projectAggregator, analysisCache);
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
        var maxDegree = Math.Max(1, _options.MaxDegreeOfParallelism);
        var projectParallelism = Math.Min(maxDegree, totalProjects);
        var documentParallelism = Math.Max(1, maxDegree / projectParallelism);
        var projectResults = new ProjectAnalysisResult?[totalProjects];
        var completedProjects = 0;
        var progressLock = new object();
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = projectParallelism, CancellationToken = cancellationToken };

        await Parallel.ForEachAsync(Enumerable.Range(0, totalProjects), parallelOptions, async (index, token) => {
            var project = projects[index];
            lock (progressLock) {
                ReportProjectProgress(progress, "プロジェクト解析中", project.Name, Volatile.Read(ref completedProjects), totalProjects);
            }

            projectResults[index] = await _projectRunner.AnalyzeAsync(project, documentParallelism, token);

            lock (progressLock) {
                var completed = Interlocked.Increment(ref completedProjects);
                ReportProjectProgress(progress, "プロジェクト解析完了", project.Name, completed, totalProjects);
            }
        });

        foreach (var projectResult in projectResults.Where(x => x is not null).OrderBy(x => x!.ProjectName, StringComparer.Ordinal)) {
            result.Projects.Add(projectResult!);
        }

        result.DependencyViolations.AddRange(Layering.ValidateProjectDependencies(result.Projects, _options.LayerRules));

        return result;
    }

    private static void ReportProjectProgress(IAnalysisProgress? progress, string phase, string projectName, int processedProjects, int totalProjects) {
        const int startPercent = 25;
        const int endPercent = 85;

        var percent = totalProjects == 0 ? startPercent : startPercent + (int)(processedProjects * (endPercent - startPercent) / (double)totalProjects);

        progress?.Report($"{phase} ({Math.Min(processedProjects, totalProjects)}/{totalProjects}) : {projectName}", percent);
    }
}
