namespace CorpusCli.Presenters.ViewModels;

/// <summary>Everything a view needs to show a range of lines from one document. Data only.</summary>
public sealed record ReadViewModel(
    string Path,
    string Collection,
    IReadOnlyList<LineViewModel> Lines,
    int TotalLines,
    bool Truncated,
    TimeSpan Elapsed)
{
    /// <summary>The line after the last one shown, or null when the document ends there.</summary>
    public int? NextLine => Lines.Count > 0 && Lines[^1].Number < TotalLines ? Lines[^1].Number + 1 : null;
}
