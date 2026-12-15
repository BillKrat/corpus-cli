using System.ComponentModel;
using CorpusCli.Core.Messages;
using CorpusCli.Mcp.Views;
using CorpusCli.Presenters.Listing;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tools;

/// <summary>The <c>corpus_list</c> tool: lists what is directly inside one corpus folder.</summary>
public sealed class ListTool
{
    public const string Name = "corpus_list";

    public const string Summary =
        "List what is directly inside one corpus folder: subfolders end with a slash, documents show their size. " +
        "With no path it lists the collections at the corpus root. Use it to discover real paths instead of guessing them.";

    private readonly IListPresenter _presenter;

    public ListTool(IListPresenter presenter)
    {
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
    }

    public async Task<CallToolResult> RunAsync(
        [Description("Corpus-relative folder, such as 05_ccel. Default: the corpus root.")] string? path = null,
        [Description("Most entries to return, 1 to 500. Default 100. The total is always reported.")] int? maxEntries = null,
        [Description("Character budget for the whole reply, 1,000 to 100,000. Default 20,000.")] int? maxCharacters = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ListRequest();
        request = request with
        {
            Path = string.IsNullOrWhiteSpace(path) ? null : path,
            MaxEntries = maxEntries ?? request.MaxEntries,
            MaxCharacters = maxCharacters ?? request.MaxCharacters,
        };

        var view = new McpListView();
        await _presenter.PresentAsync(request, view, cancellationToken).ConfigureAwait(false);

        return ToolResults.From(view.Reply);
    }
}
