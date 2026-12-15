namespace CorpusCli.Core.Messages;

/// <summary>A request to find lines in the corpus. One coarse message from a presenter to the business layer.</summary>
/// <param name="Query">Text or pattern to find, matched against one line at a time.</param>
/// <param name="Kind">Whether <paramref name="Query"/> is literal text or a regular expression.</param>
/// <param name="Folding">How tolerant the match is of case, accents and ligatures.</param>
/// <param name="Scope">
/// Corpus-relative folder or file to search, using "/" separators (for example "01_git_repos/AquinasOperaOmnia").
/// Null searches the whole corpus.
/// </param>
/// <param name="ContextLines">Lines of context returned before and after each match.</param>
/// <param name="MaxMatches">Most matching lines to return; the total count is always reported.</param>
/// <param name="MaxCharacters">Budget for the text of the whole result; the result says when it was cut.</param>
public sealed record SearchRequest(
    string Query,
    SearchKind Kind = SearchKind.Literal,
    TextFolding Folding = TextFolding.CaseAndDiacritics,
    string? Scope = null,
    int ContextLines = 2,
    int MaxMatches = 50,
    int MaxCharacters = 20_000);
