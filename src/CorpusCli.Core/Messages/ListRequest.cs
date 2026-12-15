namespace CorpusCli.Core.Messages;

/// <summary>A request to list what is directly inside one corpus folder. One coarse message from a presenter to the business layer.</summary>
/// <param name="Path">Corpus-relative folder, using "/" separators; null lists the collections at the corpus root.</param>
/// <param name="MaxEntries">Most entries to return.</param>
/// <param name="MaxCharacters">Budget for the text of the result; the result says when it was cut.</param>
public sealed record ListRequest(
    string? Path = null,
    int MaxEntries = 100,
    int MaxCharacters = 20_000);
