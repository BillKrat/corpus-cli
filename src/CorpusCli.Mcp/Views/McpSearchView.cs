using System.Globalization;
using System.Text;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Views;

/// <summary>
/// Renders a search for a model, like <c>grep -n</c>: <c>path:line:text</c> for a match and <c>path-line-text</c> for
/// context, <c>--</c> between hits, then one summary line. A model sees only the reply, so the totals travel with it.
/// </summary>
public sealed class McpSearchView : ISearchView
{
    /// <summary>Shown after an empty result, where a model is most tempted to answer from its own knowledge instead.</summary>
    internal const string NoMatchNote =
        "No match does not mean the corpus has nothing on this topic: Only .txt files are searched, one line at a time, " +
        "so try other wording or spellings (for example i/j and u/v in Latin) before concluding. Do not fill the gap " +
        "from your own knowledge unless the user explicitly asks; if you do, say that it is not from the corpus.";

    public ToolReply? Reply { get; private set; }

    public void ShowResult(SearchViewModel result)
    {
        var text = new StringBuilder();
        bool first = true;

        foreach (SearchHitViewModel hit in result.Hits)
        {
            if (!first)
            {
                text.Append("--\n");
            }

            first = false;
            string path = ViewText.Escape(hit.Path, keepTabs: false);

            foreach (LineViewModel line in hit.Lines)
            {
                char separator = line.IsMatch ? ':' : '-';
                text.Append(path).Append(separator).Append(line.Number.ToString(CultureInfo.InvariantCulture)).Append(separator)
                    .Append(ViewText.Escape(line.Text, keepTabs: true)).Append('\n');
            }
        }

        if (text.Length > 0)
        {
            text.Append('\n');
        }

        text.Append(Summarize(result));
        Reply = new ToolReply(text.ToString(), IsError: false);
    }

    public void ShowError(ErrorViewModel error) => Reply = McpErrorText.Reply(error);

    private static string Summarize(SearchViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = string.Create(c, $"Summary: {r.TotalMatches:N0} matching lines in {r.FilesWithMatches:N0} files; {r.FilesScanned:N0} files scanned in {r.Elapsed.TotalSeconds:0.0#} s.");

        if (r.Truncated)
        {
            text += string.Create(c, $" Showing the first {r.Hits.Count:N0} hits only: narrow the query or scope to see the rest.");
        }

        if (r.FilesSkipped > 0)
        {
            text += string.Create(c, $" {r.FilesSkipped:N0} files could not be read.");
        }

        if (r.TotalMatches == 0)
        {
            text += " " + NoMatchNote;
        }

        return text;
    }
}
