namespace CorpusCli.Core.Entities;

/// <summary>Where a piece of evidence came from. Lines are 1-based and inclusive.</summary>
/// <param name="Path">Corpus-relative path using "/" separators.</param>
/// <param name="Collection">First folder of the path (for example "05_ccel"); empty for a file at the corpus root.</param>
/// <param name="StartLine">First line of the cited passage.</param>
/// <param name="EndLine">Last line of the cited passage.</param>
public sealed record Citation(string Path, string Collection, int StartLine, int EndLine);
