using System.Globalization;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Views;

/// <summary>
/// Renders a listing one entry per line: a folder as <c>path/</c>, a document as <c>path</c> then a tab and its size in bytes.
/// Entries go to standard output; the summary and errors go to standard error.
/// </summary>
public sealed class ConsoleListView : IListView
{
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public ConsoleListView(TextWriter output, TextWriter error)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public void ShowResult(ListViewModel result)
    {
        foreach (EntryViewModel entry in result.Entries)
        {
            string path = ConsoleText.Escape(entry.Path, keepTabs: false);
            _output.WriteLine(entry.IsFolder ? path + "/" : string.Create(CultureInfo.InvariantCulture, $"{path}\t{entry.SizeBytes}"));
        }

        _error.WriteLine(Summarize(result));
    }

    public void ShowError(ErrorViewModel error) =>
        _error.WriteLine("corpus: " + ConsoleText.Escape(error.Message, keepTabs: false));

    private static string Summarize(ListViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string where = r.Path.Length == 0 ? "the corpus root" : ConsoleText.Escape(r.Path, keepTabs: false);
        string text = string.Create(c, $"{r.TotalEntries:N0} entries in {where}.");

        if (r.Truncated)
        {
            text += string.Create(c, $" Showing the first {r.Entries.Count:N0}; raise --max or list a deeper folder.");
        }

        return text;
    }
}
