namespace CorpusCli.Presenters.ViewModels;

/// <summary>Everything a view needs to show a finished search. Data only.</summary>
public sealed record SearchViewModel(
    IReadOnlyList<SearchHitViewModel> Hits,
    int TotalMatches,
    int FilesWithMatches,
    int FilesScanned,
    int FilesSkipped,
    bool Truncated,
    TimeSpan Elapsed);
