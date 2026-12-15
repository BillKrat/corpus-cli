using System.Globalization;
using System.Text;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Views;

/// <summary>Renders a listing for a model: a folder as <c>path/</c>, a document as <c>path</c> and its size in bytes, then a summary.</summary>
public sealed class McpListView : IListView
{
    public ToolReply? Reply { get; private set; }

    public void ShowResult(ListViewModel result)
    {
        var text = new StringBuilder();

        foreach (EntryViewModel entry in result.Entries)
        {
            string path = ViewText.Escape(entry.Path, keepTabs: false);
            text.Append(path);
            text.Append(entry.IsFolder ? "/" : string.Create(CultureInfo.InvariantCulture, $"\t{entry.SizeBytes} bytes"));
            text.Append('\n');
        }

        if (text.Length > 0)
        {
            text.Append('\n');
        }

        text.Append(Summarize(result));
        Reply = new ToolReply(text.ToString(), IsError: false);
    }

    public void ShowError(ErrorViewModel error) => Reply = McpErrorText.Reply(error);

    private static string Summarize(ListViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string where = r.Path.Length == 0 ? "the corpus root" : ViewText.Escape(r.Path, keepTabs: false);
        string text = string.Create(c, $"Summary: {r.TotalEntries:N0} entries in {where}.");

        if (r.Truncated)
        {
            text += string.Create(c, $" Showing the first {r.Entries.Count:N0} only: raise maxEntries or list a deeper folder.");
        }

        return text;
    }
}
