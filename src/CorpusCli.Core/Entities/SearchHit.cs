namespace CorpusCli.Core.Entities;

/// <summary>One matching line with its surrounding lines, ready to cite.</summary>
/// <param name="Citation">The cited range: the context lines plus the matching line.</param>
/// <param name="MatchLine">Line number of the match, inside the cited range.</param>
/// <param name="Line">Text of the matching line; a very long line is cut around the match and marked with an ellipsis.</param>
/// <param name="Before">Context lines before the match, oldest first.</param>
/// <param name="After">Context lines after the match.</param>
public sealed record SearchHit(
    Citation Citation,
    int MatchLine,
    string Line,
    IReadOnlyList<string> Before,
    IReadOnlyList<string> After);
