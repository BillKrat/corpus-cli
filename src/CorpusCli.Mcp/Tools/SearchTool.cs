using System.ComponentModel;
using CorpusCli.Core.Messages;
using CorpusCli.Mcp.Views;
using CorpusCli.Presenters.Search;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tools;

/// <summary>The <c>corpus_search</c> tool: finds lines in the corpus by exact text or regular expression.</summary>
public sealed class SearchTool
{
    public const string Name = "corpus_search";

    public const string Summary =
        "Find lines containing exact text (or a regular expression) in the CatholicCorpus. Returns grep-style lines " +
        "path:line:text with context, the total number of matching lines, and says when results were cut. " +
        "Matching ignores case, accents and ligatures (ae/oe/ss, long s, final sigma) unless exact is true. " +
        "Nothing is ranked or interpreted: you judge relevance. Cite results by path and line.";

    private readonly ISearchPresenter _presenter;

    public SearchTool(ISearchPresenter presenter)
    {
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
    }

    public async Task<CallToolResult> RunAsync(
        [Description("Text to find (or a regular expression when regex is true), matched against one line at a time. At most 1,000 characters.")] string query,
        [Description("Treat the query as a regular expression. Default false.")] bool regex = false,
        [Description("Match case and accents exactly. Default false, which ignores case, accents and ligatures.")] bool exact = false,
        [Description("Corpus-relative folder or file to search, such as 05_ccel or 01_git_repos/AquinasOperaOmnia. Default: the whole corpus.")] string? scope = null,
        [Description("Lines of context before and after each match, 0 to 10. Default 2.")] int? contextLines = null,
        [Description("Most matching lines to return, 1 to 200. Default 50. The total is always reported.")] int? maxMatches = null,
        [Description("Character budget for the whole reply, 1,000 to 100,000. Default 20,000.")] int? maxCharacters = null,
        CancellationToken cancellationToken = default)
    {
        var request = new SearchRequest(query ?? string.Empty);
        request = request with
        {
            Kind = regex ? SearchKind.Regex : SearchKind.Literal,
            Folding = exact ? TextFolding.None : TextFolding.CaseAndDiacritics,
            Scope = string.IsNullOrWhiteSpace(scope) ? null : scope,
            ContextLines = contextLines ?? request.ContextLines,
            MaxMatches = maxMatches ?? request.MaxMatches,
            MaxCharacters = maxCharacters ?? request.MaxCharacters,
        };

        var view = new McpSearchView();
        await _presenter.PresentAsync(request, view, cancellationToken).ConfigureAwait(false);

        return ToolResults.From(view.Reply);
    }
}
