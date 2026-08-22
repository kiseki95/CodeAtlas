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

    public Task<ProjectAnalysisResult?> AnalyzeAsync(Project project, CancellationToken cancellationToken = default) => AnalyzeAsync(project, 1, cancellationToken);

    public async Task<ProjectAnalysisResult?> AnalyzeAsync(Project project, int maxDocumentParallelism, CancellationToken cancellationToken = default) {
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

        var documents = project.Documents.OrderBy(document => document.FilePath, StringComparer.Ordinal).ToArray();
        var documentResults = new AnalyzedProjectDocument?[documents.Length];
        var analysisCacheContext = AnalysisCacheContext.Create(project);
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, maxDocumentParallelism), CancellationToken = cancellationToken };

        await Parallel.ForEachAsync(Enumerable.Range(0, documents.Length), parallelOptions, async (index, token) => {
            documentResults[index] = await AnalyzeDocumentAsync(documents[index], projectResult.RelativeProjectPath, analysisCacheContext, token);
        });

        foreach (var documentResult in documentResults) {
            if (documentResult?.CodeFile is not null) {
                _projectAggregator.AddCodeFile(projectResult, documentResult.CodeFile);
            } else if (documentResult?.NonCodeFile is not null) {
                _projectAggregator.AddNonCodeFile(projectResult, documentResult.NonCodeFile);
            }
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

    private async Task<AnalyzedProjectDocument?> AnalyzeDocumentAsync(Document document, string projectIdentity, AnalysisCacheContext analysisCacheContext, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();

        if (document.FilePath is null) {
            return null;
        }

        var filePath = Path.GetFullPath(document.FilePath);
        if (!_fileService.ShouldIncludeFile(filePath)) {
            return null;
        }

        if (!_options.CodeExtensions.Contains(Path.GetExtension(filePath))) {
            return new AnalyzedProjectDocument(null, _fileService.CreateNonCodeFileResult(filePath));
        }

        var relativeFilePath = _fileService.GetRelativePath(filePath);
        var cacheLookup = await _analysisCache.LookupAsync(projectIdentity, filePath, relativeFilePath, analysisCacheContext, cancellationToken);
        if (cacheLookup.Result is not null) {
            return new AnalyzedProjectDocument(cacheLookup.Result, null);
        }

        var syntaxRoot = await document.GetSyntaxRootAsync(cancellationToken);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
        if (syntaxRoot is null || semanticModel is null) {
            return null;
        }

        var fileResult = _documentRunner.Analyze(document, syntaxRoot, semanticModel, relativeFilePath);
        await _analysisCache.StoreAsync(cacheLookup, fileResult, cancellationToken);
        return new AnalyzedProjectDocument(fileResult, null);
    }

    private sealed record AnalyzedProjectDocument(CodeFileAnalysisResult? CodeFile, NonCodeFileAnalysisResult? NonCodeFile);
}
