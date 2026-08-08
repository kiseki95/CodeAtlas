using Microsoft.CodeAnalysis;
using CodeAtlas.Core.Analysis.Builders;
using CodeAtlas.Core.Analysis.Caching;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Orchestration;

internal sealed class ProjectAnalysisRunner {
    private readonly Solution _solution;
    private readonly AnalyzerOptions _options;
    private readonly IDocumentAnalysisRunner _documentRunner;
    private readonly ProjectAnalysisAggregator _projectAggregator;
    private readonly FileInclusionService _fileService;
    private readonly FileAnalysisCache _analysisCache;

    public ProjectAnalysisRunner(Solution solution, AnalyzerOptions options, FileInclusionService fileService, IDocumentAnalysisRunner documentRunner, ProjectAnalysisAggregator projectAggregator, FileAnalysisCache analysisCache) {
        _solution = solution;
        _options = options;
        _fileService = fileService;
        _documentRunner = documentRunner;
        _projectAggregator = projectAggregator;
        _analysisCache = analysisCache;
    }

    public async Task<ProjectAnalysisResult?> AnalyzeAsync(Project project, CancellationToken cancellationToken = default) {
        if (project.FilePath is null) {
            return null;
        }

        var projectPath = Path.GetFullPath(project.FilePath);
        if (!_fileService.ShouldIncludeFile(projectPath)) {
            return null;
        }

        var projectResult = new ProjectAnalysisResult {
            ProjectName = project.Name,
            ProjectPath = projectPath,
            RelativeProjectPath = _fileService.GetRelativePath(projectPath),
            LayerName = Layering.DetectLayer(project.Name, _options.LayerRules)
        };

        _projectAggregator.AddNonCodeFile(projectResult, _fileService.CreateNonCodeFileResult(projectPath));

        foreach (var reference in project.ProjectReferences) {
            var referencedProject = _solution.GetProject(reference.ProjectId);
            if (referencedProject is not null) {
                projectResult.ProjectReferences.Add(referencedProject.Name);
            }
        }

        foreach (var document in project.Documents.OrderBy(d => d.FilePath)) {
            cancellationToken.ThrowIfCancellationRequested();

            if (document.FilePath is null) {
                continue;
            }

            var filePath = Path.GetFullPath(document.FilePath);
            if (!_fileService.ShouldIncludeFile(filePath)) {
                continue;
            }

            var ext = Path.GetExtension(filePath);
            if (!_options.CodeExtensions.Contains(ext)) {
                _projectAggregator.AddNonCodeFile(projectResult, _fileService.CreateNonCodeFileResult(filePath));
                continue;
            }

            var relativeFilePath = _fileService.GetRelativePath(filePath);
            var cacheLookup = await _analysisCache.LookupAsync(projectResult.RelativeProjectPath, filePath, relativeFilePath, cancellationToken);

            if (cacheLookup.Result is not null) {
                _projectAggregator.AddCodeFile(projectResult, cacheLookup.Result);
                continue;
            }

            var syntaxRoot = await document.GetSyntaxRootAsync(cancellationToken);
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

            if (syntaxRoot is null || semanticModel is null) {
                continue;
            }

            var fileResult = _documentRunner.Analyze(document, syntaxRoot, semanticModel, relativeFilePath);

            _projectAggregator.AddCodeFile(projectResult, fileResult);
            await _analysisCache.StoreAsync(cacheLookup, fileResult, cancellationToken);
        }

        foreach (var extraFile in _fileService.EnumerateProjectLocalFiles(projectPath)) {
            cancellationToken.ThrowIfCancellationRequested();

            if (projectResult.ContainsFile(extraFile)) {
                continue;
            }

            _projectAggregator.AddNonCodeFile(projectResult, _fileService.CreateNonCodeFileResult(extraFile));
        }

        return projectResult;
    }
}
