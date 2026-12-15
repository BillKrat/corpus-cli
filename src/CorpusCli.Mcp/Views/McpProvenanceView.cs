using System.Text;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Views;

/// <summary>
/// Renders provenance for a model as <c>label: value</c> lines. A document the corpus records nothing about is reported
/// as unknown, with a reminder that unknown is not permission, so a model never presents a guess as a licence.
/// </summary>
public sealed class McpProvenanceView : IProvenanceView
{
    public ToolReply? Reply { get; private set; }

    public void ShowResult(ProvenanceViewModel result)
    {
        var text = new StringBuilder();
        text.Append("Document: ").Append(ViewText.Escape(result.Path, keepTabs: false)).Append('\n');

        if (!result.IsKnown)
        {
            text.Append("Source and licence: unknown (the corpus records none for this document). Do not assume it is public domain.");
        }
        else
        {
            foreach (ProvenanceFieldViewModel field in result.Fields)
            {
                text.Append(field.Label).Append(": ").Append(ViewText.Escape(field.Value, keepTabs: false)).Append('\n');
            }
        }

        Reply = new ToolReply(text.ToString().TrimEnd('\n'), IsError: false);
    }

    public void ShowError(ErrorViewModel error) => Reply = McpErrorText.Reply(error);
}
