using System.Globalization;
using System.Text;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Views;

/// <summary>Renders a read for a model: <c>path:line:text</c> for every line, so each line carries its own citation, then a summary.</summary>
public sealed class McpReadView : IReadView
{
    public ToolReply? Reply { get; private set; }

    public void ShowResult(ReadViewModel result)
    {
        var text = new StringBuilder();
        string path = ViewText.Escape(result.Path, keepTabs: false);

        foreach (LineViewModel line in result.Lines)
        {
            text.Append(path).Append(':').Append(line.Number.ToString(CultureInfo.InvariantCulture)).Append(':')
                .Append(ViewText.Escape(line.Text, keepTabs: true)).Append('\n');
        }

        if (text.Length > 0)
        {
            text.Append('\n');
        }

        text.Append(Summarize(result));
        Reply = new ToolReply(text.ToString(), IsError: false);
    }

    public void ShowError(ErrorViewModel error) => Reply = McpErrorText.Reply(error);

    private static string Summarize(ReadViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = r.Lines.Count == 0
            ? string.Create(c, $"Summary: no lines; the document has {r.TotalLines:N0} lines.")
            : string.Create(c, $"Summary: lines {r.Lines[0].Number:N0} to {r.Lines[^1].Number:N0} of {r.TotalLines:N0}.");

        if (r.NextLine is { } next)
        {
            text += string.Create(c, $" Continue with startLine {next}.");
        }

        if (r.Truncated)
        {
            text += " Cut to the character budget: read fewer lines or raise maxCharacters.";
        }

        return text;
    }
}
