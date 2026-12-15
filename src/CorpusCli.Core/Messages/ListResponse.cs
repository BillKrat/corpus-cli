using CorpusCli.Core.Entities;

namespace CorpusCli.Core.Messages;

/// <summary>The folders and documents directly inside one corpus folder, folders first, each group in name order.</summary>
/// <param name="Path">Corpus-relative folder that was listed; empty for the corpus root.</param>
/// <param name="Entries">The entries returned, in order.</param>
/// <param name="TotalEntries">How many entries the folder has in all, so a reader knows what was left out.</param>
/// <param name="Truncated">True when the entry or character limit cut the result short.</param>
public sealed record ListResponse(
    string Path,
    IReadOnlyList<CorpusEntry> Entries,
    int TotalEntries,
    bool Truncated);
