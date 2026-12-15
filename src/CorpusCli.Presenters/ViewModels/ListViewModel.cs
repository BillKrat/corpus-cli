namespace CorpusCli.Presenters.ViewModels;

/// <summary>One folder or document shown in a listing.</summary>
public sealed record EntryViewModel(string Path, string Name, bool IsFolder, long? SizeBytes);

/// <summary>Everything a view needs to show a folder listing. Data only.</summary>
public sealed record ListViewModel(
    string Path,
    IReadOnlyList<EntryViewModel> Entries,
    int TotalEntries,
    bool Truncated,
    TimeSpan Elapsed);
