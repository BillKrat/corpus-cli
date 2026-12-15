namespace CorpusCli.Presenters.ViewModels;

/// <summary>A failure written for the user: no stack trace, no local paths.</summary>
public sealed record ErrorViewModel(SearchOutcome Kind, string Message);
