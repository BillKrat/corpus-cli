using System.Globalization;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Views;

/// <summary>
/// Renders a read like <c>grep -n</c>: <c>path:line:text</c> for every line, so each line carries its own citation.
/// Lines go to standard output; the range summary and errors go to standard error.
/// </summary>
public sealed class ConsoleReadView : IReadView
{
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public ConsoleReadView(TextWriter output, TextWriter error)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public void ShowResult(ReadViewModel result)
    {
        string path = ConsoleText.Escape(result.Path, keepTabs: false);

        foreach (LineViewModel line in result.Lines)
        {
            _output.WriteLine($"{path}:{line.Number}:{ConsoleText.Escape(line.Text, keepTabs: true)}");
        }

        _error.WriteLine(Summarize(result));
    }

    public void ShowError(ErrorViewModel error) =>
        _error.WriteLine("corpus: " + ConsoleText.Escape(error.Message, keepTabs: false));

    private static string Summarize(ReadViewModel r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = r.Lines.Count == 0
            ? string.Create(c, $"No lines; the document has {r.TotalLines:N0} lines.")
            : string.Create(c, $"Lines {r.Lines[0].Number:N0} to {r.Lines[^1].Number:N0} of {r.TotalLines:N0} in {r.Elapsed.TotalSeconds:0.0#} s.");

        if (r.NextLine is { } next)
        {
            text += string.Create(c, $" Continue with --start {next}.");
        }

        if (r.Truncated)
        {
            text += " Cut to the character budget; read fewer lines or raise --max-chars.";
        }

        return text;
    }
}
