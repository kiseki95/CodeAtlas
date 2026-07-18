using System.Text.RegularExpressions;
using TokenAwareDictionaryCompression.Candidates;
using TokenAwareDictionaryCompression.Documents;

namespace CodeAtlas.Core.OutputCompression;

internal static class DependencyMapCandidateProvider {
    private static readonly Regex QualifiedNameRegex = new(
        @"(?<![A-Za-z0-9_])(?:[A-Za-z_][A-Za-z0-9_]*\.)+[A-Za-z_][A-Za-z0-9_]*",
        RegexOptions.Compiled |
        RegexOptions.CultureInvariant);

    public static IReadOnlyList<ReplacementCandidate> ExtractCandidates(
        IReadOnlyList<SourceDocument> documents,
        CancellationToken cancellationToken = default) {
        var occurrences = new Dictionary<
            (string Value, CandidateKind Kind),
            List<CandidateOccurrence>>();

        foreach (var document in documents) {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (Match match in QualifiedNameRegex.Matches(
                         document.Content)) {
                Add(
                    occurrences,
                    document.Id,
                    match.Value,
                    CandidateKind.QualifiedType,
                    match.Index,
                    match.Length);

                var dotCount = 0;
                for (var index = 0; index < match.Value.Length; index++) {
                    if (match.Value[index] != '.') {
                        continue;
                    }

                    dotCount++;
                    if (dotCount < 2) {
                        continue;
                    }

                    Add(
                        occurrences,
                        document.Id,
                        match.Value[..index],
                        CandidateKind.NamespacePrefix,
                        match.Index,
                        index);
                }
            }
        }

        return occurrences
            .OrderBy(pair => pair.Key.Kind)
            .ThenBy(pair => pair.Key.Value, StringComparer.Ordinal)
            .Select(pair => new ReplacementCandidate(
                pair.Key.Value,
                pair.Key.Kind,
                pair.Value))
            .ToArray();
    }

    private static void Add(
        IDictionary<(string Value, CandidateKind Kind),
            List<CandidateOccurrence>> occurrences,
        string documentId,
        string value,
        CandidateKind kind,
        int start,
        int length) {
        var key = (value, kind);
        if (!occurrences.TryGetValue(key, out var items)) {
            items = [];
            occurrences.Add(key, items);
        }

        items.Add(new CandidateOccurrence(
            documentId,
            start,
            length));
    }
}
