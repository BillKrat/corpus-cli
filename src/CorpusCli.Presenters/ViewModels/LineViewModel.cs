namespace CorpusCli.Presenters.ViewModels;

/// <summary>One line shown to the user, numbered as in the source file.</summary>
public sealed record LineViewModel(int Number, string Text, bool IsMatch);
