using System.ComponentModel;
using CorpusCli.Core.Messages;
using CorpusCli.Mcp.Views;
using CorpusCli.Presenters.Sources;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tools;

/// <summary>The <c>corpus_provenance</c> tool: reports the source and licence the corpus records for a document.</summary>
public sealed class ProvenanceTool
{
    public const string Name = "corpus_provenance";

    public const string Summary =
        "Report the source, licence and attribution the corpus records for one document, taken from the nearest source " +
        "file. If the corpus records nothing the reply says unknown: never assume such a document is public domain. " +
        "Check provenance before quoting a passage at length.";

    private readonly IProvenancePresenter _presenter;

    public ProvenanceTool(IProvenancePresenter presenter)
    {
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
    }

    public async Task<CallToolResult> RunAsync(
        [Description("Corpus-relative path of the document, exactly as cited by corpus_search or corpus_list.")] string path,
        CancellationToken cancellationToken = default)
    {
        var view = new McpProvenanceView();
        await _presenter.PresentAsync(new ProvenanceRequest(path ?? string.Empty), view, cancellationToken).ConfigureAwait(false);

        return ToolResults.From(view.Reply);
    }
}
