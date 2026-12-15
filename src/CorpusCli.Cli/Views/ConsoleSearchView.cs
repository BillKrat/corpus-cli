using System.Globalization;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Views;

/// <summary>
/// Renders a search like <c>grep -n</c>: <c>path:line:text</c> for a match and <c>path-line-text</c> for context,
/// with <c>--</c> between hits. Results go to standard output; the summary and errors go to standard error.
/// </summary>
public sealed class ConsoleSearchView : ISearchView
{
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public ConsoleSearchView(TextWriter output, TextWriter error)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public void ShowResult(SearchViewModel result)
    {
        bool first = true;
        foreach (SearchHitViewModel hit in result.Hits)
        {
            if (!first)
            {
                _output.WriteLine("--");
            }

            first = false;
            string path = ConsoleText.Escape(hit.Path, keepTabs: false);

            foreach (LineViewModel line in hit.Lines)
            {
                char separator = line.IsMatch ? ':' : '-';
                _output.WriteLine($"{path}{separator}{line.Number}{separator}{ConsoleText.Escape(line.Text, keepTabs: true)}");
            }
        }

        _error.WriteLine(Summarize(result));
    }

    public void ShowError(ErrorViewModel error) =>
        _error.WriteLine("corpus: " + ConsoleText.Escape(error.Message, keepTabs: false));

    private static string Summarize(SearchViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = string.Create(c, $"{r.TotalMatches:N0} matching lines in {r.FilesWithMatches:N0} files; {r.FilesScanned:N0} files scanned in {r.Elapsed.TotalSeconds:0.0#} s.");

        if (r.Truncated)
        {
            text += string.Create(c, $" Showing the first {r.Hits.Count:N0}; narrow the query or scope to see the rest.");
        }

        if (r.FilesSkipped > 0)
        {
            text += string.Create(c, $" {r.FilesSkipped:N0} files could not be read.");
        }

        return text;
    }
}
