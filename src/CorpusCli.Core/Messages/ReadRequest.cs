namespace CorpusCli.Core.Messages;

/// <summary>A request to read a range of lines from one document. One coarse message from a presenter to the business layer.</summary>
/// <param name="Path">Corpus-relative path of the document, using "/" separators, as cited by a search.</param>
/// <param name="StartLine">First line to return, 1-based.</param>
/// <param name="LineCount">Most lines to return.</param>
/// <param name="MaxCharacters">Budget for the text of the result; the result says when it was cut.</param>
public sealed record ReadRequest(
    string Path,
    int StartLine = 1,
    int LineCount = 100,
    int MaxCharacters = 20_000);
