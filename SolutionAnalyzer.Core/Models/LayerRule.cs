namespace SolutionAnalyzer.Models;

internal sealed record LayerRule(string LayerName, string[]? AllowedDependencies);