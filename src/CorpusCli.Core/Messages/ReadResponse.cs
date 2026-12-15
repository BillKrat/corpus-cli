using CorpusCli.Core.Entities;

namespace CorpusCli.Core.Messages;

/// <summary>A range of lines from one document, ready to cite.</summary>
/// <param name="Citation">Path, collection and the first and last line actually returned.</param>
/// <param name="Lines">The lines, in order, exactly as in the document.</param>
/// <param name="TotalLines">How many lines the whole document has, so a reader knows what remains.</param>
/// <param name="Truncated">True when the character budget cut the result short of the lines requested.</param>
public sealed record ReadResponse(
    Citation Citation,
    IReadOnlyList<string> Lines,
    int TotalLines,
    bool Truncated);
