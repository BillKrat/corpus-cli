using CorpusCli.Cli.Views;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Cli.Commands;

public sealed class CliApplication : ICliApplication
{
    public const int ExitOk = 0;
    public const int ExitUnavailable = 4;
    public const int ExitInvalid = 2;
    public const int ExitNotFound = 3;

    private const string Usage = """
        corpus: read-only research over a local copy of the CatholicCorpus text.

        Usage:
          corpus search <query> [options]

        Options:
          --regex            treat the query as a regular expression (case is ignored unless --exact)
          --exact            match case and accents exactly (default ignores case, accents and ligatures)
          -s, --scope <path> search only this corpus-relative folder or file, e.g. 05_ccel
          -C, --context <n>  lines of context around each match (default 2, up to 10)
          -m, --max <n>      most matching lines to show (default 50, up to 200)
          --max-chars <n>    character budget for the whole result (default 20000)

        Set CORPUS_ROOT to the folder that holds the corpus text (the extracted .txt files).
        Results go to standard output as path:line:text; the summary goes to standard error.
        Exit codes: 0 ok, 2 bad request, 3 not found, 4 corpus not readable.
        """;

    private readonly ISearchPresenter _search;
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public CliApplication(ISearchPresenter search, TextWriter output, TextWriter error)
    {
        _search = search ?? throw new ArgumentNullException(nameof(search));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Count == 0)
        {
            _error.WriteLine(Usage);

            return ExitInvalid;
        }

        switch (args[0])
        {
            case "help" or "--help" or "-h":
                _output.WriteLine(Usage);

                return ExitOk;
            case "search":
                return await RunSearchAsync(args.Skip(1).ToArray(), cancellationToken).ConfigureAwait(false);
            default:
                _error.WriteLine($"corpus: unknown command \"{ConsoleText.Escape(args[0], keepTabs: false)}\". Run \"corpus help\".");

                return ExitInvalid;
        }
    }

    private async Task<int> RunSearchAsync(string[] args, CancellationToken cancellationToken)
    {
        SearchParseResult parsed = SearchArgumentParser.Parse(args);
        if (parsed.Request is null)
        {
            _error.WriteLine("corpus: " + parsed.Error);

            return ExitInvalid;
        }

        var view = new ConsoleSearchView(_output, _error);
        SearchOutcome outcome = await _search.PresentAsync(parsed.Request, view, cancellationToken).ConfigureAwait(false);

        return outcome switch
        {
            SearchOutcome.Success => ExitOk,
            SearchOutcome.InvalidRequest => ExitInvalid,
            SearchOutcome.NotFound => ExitNotFound,
            _ => ExitUnavailable,
        };
    }
}
