using CorpusCli.Cli.Views;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.Sources;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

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
          corpus read <path> [options]
          corpus list [path] [options]
          corpus provenance <path>
          corpus mcp

        Search options:
          --regex            treat the query as a regular expression (case is ignored unless --exact)
          --exact            match case and accents exactly (default ignores case, accents and ligatures)
          -s, --scope <path> search only this corpus-relative folder or file, e.g. 05_ccel
          -C, --context <n>  lines of context around each match (default 2, up to 10)
          -m, --max <n>      most matching lines to show (default 50, up to 200)
          --max-chars <n>    character budget for the whole result (default 20000)

        Read options (path is a corpus-relative document, as cited by a search):
          -n, --start <n>    first line to show (default 1)
          -l, --lines <n>    most lines to show (default 100, up to 500)
          --max-chars <n>    character budget for the whole result (default 20000)

        List options (no path lists the collections at the corpus root):
          -m, --max <n>      most entries to show (default 100, up to 500)
          --max-chars <n>    character budget for the whole result (default 20000)

        Provenance reports the source and licence the corpus records for a document, or says they are unknown.

        Mcp runs a Model Context Protocol server on standard input and output, exposing the four commands above as
        the tools corpus_search, corpus_read, corpus_list and corpus_provenance for an AI client to call.

        Set CORPUS_ROOT to the folder that holds the corpus text (the extracted .txt files).
        Results go to standard output as path:line:text; the summary goes to standard error.
        Exit codes: 0 ok, 2 bad request, 3 not found, 4 corpus not readable.
        """;

    private readonly ISearchPresenter _search;
    private readonly IReadPresenter _read;
    private readonly IListPresenter _list;
    private readonly IProvenancePresenter _provenance;
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public CliApplication(
        ISearchPresenter search,
        IReadPresenter read,
        IListPresenter list,
        IProvenancePresenter provenance,
        TextWriter output,
        TextWriter error)
    {
        _search = search ?? throw new ArgumentNullException(nameof(search));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _list = list ?? throw new ArgumentNullException(nameof(list));
        _provenance = provenance ?? throw new ArgumentNullException(nameof(provenance));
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

        string[] rest = args.Skip(1).ToArray();

        switch (args[0])
        {
            case "help" or "--help" or "-h":
                _output.WriteLine(Usage);

                return ExitOk;
            case "search":
                SearchParseResult search = SearchArgumentParser.Parse(rest);

                return await Execute(search.Request, search.Error, request =>
                    _search.PresentAsync(request, new ConsoleSearchView(_output, _error), cancellationToken)).ConfigureAwait(false);
            case "read":
                ReadParseResult read = ReadArgumentParser.Parse(rest);

                return await Execute(read.Request, read.Error, request =>
                    _read.PresentAsync(request, new ConsoleReadView(_output, _error), cancellationToken)).ConfigureAwait(false);
            case "list":
                ListParseResult list = ListArgumentParser.Parse(rest);

                return await Execute(list.Request, list.Error, request =>
                    _list.PresentAsync(request, new ConsoleListView(_output, _error), cancellationToken)).ConfigureAwait(false);
            case "provenance":
                ProvenanceParseResult provenance = ProvenanceArgumentParser.Parse(rest);

                return await Execute(provenance.Request, provenance.Error, request =>
                    _provenance.PresentAsync(request, new ConsoleProvenanceView(_output, _error), cancellationToken)).ConfigureAwait(false);
            default:
                _error.WriteLine($"corpus: unknown command \"{ViewText.Escape(args[0], keepTabs: false)}\". Run \"corpus help\".");

                return ExitInvalid;
        }
    }

    // A request that did not parse never reaches a presenter; one that did is presented and its outcome becomes the exit code.
    private async Task<int> Execute<TRequest>(TRequest? request, string? parseError, Func<TRequest, Task<UseCaseOutcome>> present)
        where TRequest : class
    {
        if (request is null)
        {
            _error.WriteLine("corpus: " + parseError);

            return ExitInvalid;
        }

        UseCaseOutcome outcome = await present(request).ConfigureAwait(false);

        return outcome switch
        {
            UseCaseOutcome.Success => ExitOk,
            UseCaseOutcome.InvalidRequest => ExitInvalid,
            UseCaseOutcome.NotFound => ExitNotFound,
            _ => ExitUnavailable,
        };
    }
}
