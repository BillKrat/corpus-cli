namespace CorpusCli.Presenters.ViewModels;

/// <summary>A match with its context, flattened to numbered lines so any view can render it.</summary>
public sealed record SearchHitViewModel(string Path, string Collection, int MatchLine, IReadOnlyList<LineViewModel> Lines);
