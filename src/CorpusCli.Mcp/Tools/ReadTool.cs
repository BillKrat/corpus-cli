using System.ComponentModel;
using CorpusCli.Core.Messages;
using CorpusCli.Mcp.Views;
using CorpusCli.Presenters.Read;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tools;

/// <summary>The <c>corpus_read</c> tool: reads a bounded range of lines from one document.</summary>
public sealed class ReadTool
{
    public const string Name = "corpus_read";

    public const string Summary =
        "Read a bounded range of lines from one corpus document, as path:line:text so every line carries its own citation. " +
        "Use the path and line number from corpus_search to see what surrounds a match. Line numbers are the same as in " +
        "corpus_search. The reply says which line to continue from.";

    private readonly IReadPresenter _presenter;

    public ReadTool(IReadPresenter presenter)
    {
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
    }

    public async Task<CallToolResult> RunAsync(
        [Description("Corpus-relative path of the document, exactly as cited by corpus_search or corpus_list.")] string path,
        [Description("First line to return, 1-based. Default 1.")] int? startLine = null,
        [Description("Most lines to return, 1 to 500. Default 100.")] int? lineCount = null,
        [Description("Character budget for the whole reply, 1,000 to 100,000. Default 20,000.")] int? maxCharacters = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ReadRequest(path ?? string.Empty);
        request = request with
        {
            StartLine = startLine ?? request.StartLine,
            LineCount = lineCount ?? request.LineCount,
            MaxCharacters = maxCharacters ?? request.MaxCharacters,
        };

        var view = new McpReadView();
        await _presenter.PresentAsync(request, view, cancellationToken).ConfigureAwait(false);

        return ToolResults.From(view.Reply);
    }
}
