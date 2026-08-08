using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using CodeAtlas.Core.Models;
using System.Text;

namespace CodeAtlas.Core.Infrastructure;

internal static class RoslynTextChunker {
    public static List<CodeFileChunk> Split(CodeFileAnalysisResult file, int maxChars, CancellationToken cancellationToken = default) {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(file.CSharpLanguageVersion).WithPreprocessorSymbols(file.PreprocessorSymbols);
        var root = CSharpSyntaxTree.ParseText(file.SourceCode, parseOptions, cancellationToken: cancellationToken).GetRoot(cancellationToken);
        return Split(root, new SourceTextProvider(file.SourceCode), maxChars);
    }

    public static List<CodeFileChunk> Split(SyntaxNode root, SourceTextProvider sourceProvider, int maxChars) {
        var source = sourceProvider.GetText(root);
        if (string.IsNullOrWhiteSpace(source) || source.Length <= maxChars) {
            return [
                new CodeFileChunk {
                    Index = 1,
                    Kind = "File",
                    Hint = "Whole file",
                    Content = source
                }
            ];
        }

        var topNodes = GetTopLevelChunkNodes(root).ToList();
        if (topNodes.Count == 0) {
            return BuildFallbackChunks(source, maxChars, "Fallback", "No top-level nodes");
        }

        var rawParts = new List<(string Kind, string Hint, string Content)>();

        foreach (var node in topNodes) {
            var text = sourceProvider.GetText(node);
            if (string.IsNullOrWhiteSpace(text)) {
                continue;
            }

            var kind = GetKind(node);
            var hint = GetHint(node);

            if (text.Length <= maxChars) {
                rawParts.Add((kind, hint, text));
                continue;
            }

            var memberNodes = GetNestedChunkNodes(node).ToList();
            if (memberNodes.Count == 0) {
                rawParts.AddRange(BuildFallbackChunks(text, maxChars, $"{kind}:Part", hint).Select(x => (x.Kind, x.Hint, x.Content)));
                continue;
            }

            foreach (var sub in memberNodes) {
                var subText = sourceProvider.GetText(sub);
                if (string.IsNullOrWhiteSpace(subText)) {
                    continue;
                }

                var subKind = GetKind(sub);
                var subHint = $"{hint} / {GetHint(sub)}";

                if (subText.Length <= maxChars) {
                    rawParts.Add((subKind, subHint, subText));
                } else {
                    rawParts.AddRange(BuildFallbackChunks(subText, maxChars, $"{subKind}:Part", subHint).Select(x => (x.Kind, x.Hint, x.Content)));
                }
            }
        }

        return MergeParts(rawParts, maxChars);
    }

    private static IEnumerable<SyntaxNode> GetTopLevelChunkNodes(SyntaxNode root) {
        if (root is CompilationUnitSyntax cu) {
            foreach (var member in cu.Members) {
                yield return member;
            }
        }
    }

    private static IEnumerable<SyntaxNode> GetNestedChunkNodes(SyntaxNode node) {
        switch (node) {
            case BaseNamespaceDeclarationSyntax ns:
                foreach (var member in ns.Members) {
                    yield return member;
                }
                yield break;

            case TypeDeclarationSyntax typeDecl:
                foreach (var member in typeDecl.Members) {
                    yield return member;
                }
                yield break;

            case EnumDeclarationSyntax enumDecl:
                foreach (var member in enumDecl.Members) {
                    yield return member;
                }
                yield break;

            default:
                yield break;
        }
    }

    private static List<CodeFileChunk> MergeParts(List<(string Kind, string Hint, string Content)> parts, int maxChars) {
        var result = new List<CodeFileChunk>();
        var buffer = new StringBuilder();
        var currentKind = "";
        var currentHint = "";
        var index = 1;

        foreach (var part in parts) {
            if (string.IsNullOrWhiteSpace(part.Content)) {
                continue;
            }

            var candidateLength = buffer.Length == 0
                ? part.Content.Length
                : buffer.Length + Environment.NewLine.Length * 2 + part.Content.Length;

            if (candidateLength <= maxChars) {
                if (buffer.Length == 0) {
                    currentKind = part.Kind;
                    currentHint = part.Hint;
                    buffer.Append(part.Content.Trim());
                } else {
                    buffer.AppendLine();
                    buffer.AppendLine();
                    buffer.Append(part.Content.Trim());
                    currentKind = "Mixed";
                    currentHint = "Merged structural chunk";
                }
            } else {
                if (buffer.Length > 0) {
                    result.Add(new CodeFileChunk { Index = index++, Kind = currentKind, Hint = currentHint, Content = buffer.ToString() });
                    buffer.Clear();
                }

                if (part.Content.Length <= maxChars) {
                    currentKind = part.Kind;
                    currentHint = part.Hint;
                    buffer.Append(part.Content.Trim());
                } else {
                    foreach (var fallback in BuildFallbackChunks(part.Content, maxChars, $"{part.Kind}:Part", part.Hint)) {
                        fallback.Index = index++;
                        result.Add(fallback);
                    }
                }
            }
        }

        if (buffer.Length > 0) {
            result.Add(new CodeFileChunk { Index = index, Kind = currentKind, Hint = currentHint, Content = buffer.ToString() });
        }

        return result;
    }

    private static List<CodeFileChunk> BuildFallbackChunks(string text, int maxChars, string kind, string hint) {
        var result = new List<CodeFileChunk>();
        var offset = 0;
        var index = 1;

        while (offset < text.Length) {
            var take = Math.Min(maxChars, text.Length - offset);

            if (offset + take < text.Length) {
                var cut = text.AsSpan(offset, take).LastIndexOf('\n');
                if (cut > take * 0.6) {
                    result.Add(new CodeFileChunk { Index = index++, Kind = kind, Hint = hint, Content = text.Substring(offset, cut + 1) });
                    offset += cut + 1;
                    continue;
                }
            }

            result.Add(new CodeFileChunk { Index = index++, Kind = kind, Hint = hint, Content = text.Substring(offset, take) });
            offset += take;
        }

        return result;
    }

    private static string GetKind(SyntaxNode node) =>
        node switch {
            FileScopedNamespaceDeclarationSyntax => "Namespace",
            NamespaceDeclarationSyntax => "Namespace",
            ClassDeclarationSyntax => "Class",
            RecordDeclarationSyntax => "Record",
            InterfaceDeclarationSyntax => "Interface",
            EnumDeclarationSyntax => "Enum",
            StructDeclarationSyntax => "Struct",
            MethodDeclarationSyntax => "Method",
            ConstructorDeclarationSyntax => "Constructor",
            PropertyDeclarationSyntax => "Property",
            FieldDeclarationSyntax => "Field",
            EventDeclarationSyntax => "Event",
            _ => node.Kind().ToString()
        };

    private static string GetHint(SyntaxNode node) =>
        node switch {
            BaseNamespaceDeclarationSyntax ns => ns.Name.ToString(),
            TypeDeclarationSyntax td => td.Identifier.Text,
            EnumDeclarationSyntax ed => ed.Identifier.Text,
            MethodDeclarationSyntax md => md.Identifier.Text,
            ConstructorDeclarationSyntax cd => cd.Identifier.Text,
            PropertyDeclarationSyntax pd => pd.Identifier.Text,
            FieldDeclarationSyntax fd => string.Join(", ", fd.Declaration.Variables.Select(x => x.Identifier.Text)),
            EventDeclarationSyntax ev => ev.Identifier.Text,
            _ => node.Kind().ToString()
        };
}

internal sealed class SourceTextProvider(string source) {
    private readonly string _source = source ?? "";

    public string GetText(SyntaxNode node) {
        var span = node.FullSpan;
        if (span.Start < 0 || span.End > _source.Length || span.Start >= span.End) {
            return "";
        }

        return _source.Substring(span.Start, span.Length);
    }
}
