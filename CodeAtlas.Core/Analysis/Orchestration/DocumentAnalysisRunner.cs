using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using CodeAtlas.Core.Analysis.Collectors;
using CodeAtlas.Core.Analysis.Evaluators;
using CodeAtlas.Core.Infrastructure;
using CodeAtlas.Core.Models;

namespace CodeAtlas.Core.Analysis.Orchestration;

internal interface IDocumentAnalysisRunner {
    CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath);
}

internal sealed class DocumentAnalysisRunner : IDocumentAnalysisRunner {
    public CodeFileAnalysisResult Analyze(Document document, SyntaxNode root, SemanticModel semanticModel, string relativeFilePath) {
        var filePath = Path.GetFullPath(document.FilePath!);
        var sourceCode = root.SyntaxTree.GetText().ToString();
        var parseOptions = document.Project.ParseOptions as CSharpParseOptions ?? CSharpParseOptions.Default;

        var fileResult = new CodeFileAnalysisResult {
            FilePath = filePath,
            RelativeFilePath = relativeFilePath,
            FileName = Path.GetFileName(filePath),
            SourceCode = sourceCode,
            CSharpLanguageVersion = parseOptions.LanguageVersion
        };
        fileResult.PreprocessorSymbols.UnionWith(parseOptions.PreprocessorSymbolNames);

        SyntaxInfoCollector.Collect(root, fileResult);
        TypeRelationshipCollector.Collect(root, semanticModel, fileResult);
        DiRegistrationCollector.Collect(root, semanticModel, fileResult);
        ClassDependencyCollector.Collect(root, semanticModel, fileResult);

        RiskEvaluator.Evaluate(root, fileResult);

        return fileResult;
    }
}
