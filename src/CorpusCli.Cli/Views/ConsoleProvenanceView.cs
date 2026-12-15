using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Views;

/// <summary>
/// Renders provenance as <c>label: value</c> lines on standard output. A document the corpus records nothing about
/// is reported as unknown, never as public domain by default.
/// </summary>
public sealed class ConsoleProvenanceView : IProvenanceView
{
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public ConsoleProvenanceView(TextWriter output, TextWriter error)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public void ShowResult(ProvenanceViewModel result)
    {
        _output.WriteLine("Document: " + ConsoleText.Escape(result.Path, keepTabs: false));

        if (!result.IsKnown)
        {
            _output.WriteLine("Source and licence: unknown (the corpus records none for this document).");

            return;
        }

        foreach (ProvenanceFieldViewModel field in result.Fields)
        {
            _output.WriteLine($"{field.Label}: {ConsoleText.Escape(field.Value, keepTabs: false)}");
        }
    }

    public void ShowError(ErrorViewModel error) =>
        _error.WriteLine("corpus: " + ConsoleText.Escape(error.Message, keepTabs: false));
}
