using Microsoft.CodeAnalysis;
using CodeAtlas.Core.Analysis.Collectors;
using CodeAtlas.Core.Analysis.Evaluators;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Orchestration;

internal interface IDocumentAnalysisRunner {
    CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath);
}

internal sealed class DocumentAnalysisRunner(AnalyzerOptions options) : IDocumentAnalysisRunner {
    private readonly AnalyzerOptions _options = options;

    public CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath) {
        var filePath = Path.GetFullPath(document.FilePath!);
        var sourceCode = root.SyntaxTree.GetText().ToString();

        var fileResult = new CodeFileAnalysisResult {
            FilePath = filePath,
            RelativeFilePath = relativeFilePath,
            FileName = Path.GetFileName(filePath),
            SourceCode = sourceCode
        };

        SyntaxInfoCollector.Collect(root, fileResult);
        TypeRelationshipCollector.Collect(root, semanticModel, fileResult);
        DiRegistrationCollector.Collect(root, semanticModel, fileResult);
        ClassDependencyCollector.Collect(root, semanticModel, fileResult);

        RiskEvaluator.Evaluate(root, fileResult);

        var chunkProvider = new SourceTextProvider(sourceCode);
        fileResult.CodeChunks.AddRange(RoslynTextChunker.Split(root, chunkProvider, _options.MaxCharsPerChunk));

        return fileResult;
    }
}
