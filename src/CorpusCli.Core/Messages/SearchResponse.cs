using CorpusCli.Core.Entities;

namespace CorpusCli.Core.Messages;

/// <summary>The result of a search. A "match" is one matching line.</summary>
/// <param name="Hits">The hits returned, ordered by path and then line number.</param>
/// <param name="TotalMatches">Every matching line found in scope, including those not returned.</param>
/// <param name="FilesWithMatches">How many files contain at least one match.</param>
/// <param name="FilesScanned">How many files were read.</param>
/// <param name="FilesSkipped">Files in scope that could not be read and were left out.</param>
/// <param name="Truncated">True when <paramref name="Hits"/> holds fewer matches than <paramref name="TotalMatches"/>.</param>
public sealed record SearchResponse(
    IReadOnlyList<SearchHit> Hits,
    int TotalMatches,
    int FilesWithMatches,
    int FilesScanned,
    int FilesSkipped,
    bool Truncated);
