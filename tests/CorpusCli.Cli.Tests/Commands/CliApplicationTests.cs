using CorpusCli.Cli.Commands;
using CorpusCli.Cli.Tests.Support;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Tests.Commands;

public class CliApplicationTests
{
    private sealed class FakePresenter : ISearchPresenter
    {
        private readonly Action<ISearchView> _act;
        private readonly UseCaseOutcome _outcome;

        public FakePresenter(UseCaseOutcome outcome, Action<ISearchView>? act = null)
        {
            _outcome = outcome;
            _act = act ?? (_ => { });
        }

        public SearchRequest? Received { get; private set; }

        public Task<UseCaseOutcome> PresentAsync(SearchRequest request, ISearchView view, CancellationToken cancellationToken)
        {
            Received = request;
            _act(view);

            return Task.FromResult(_outcome);
        }
    }

    private static async Task<(int Code, string Out, string Err)> Run(FakePresenter presenter, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var app = new CliApplication(presenter, new UnusedReadPresenter(), new UnusedListPresenter(), new UnusedProvenancePresenter(), output, error);
        int code = await app.RunAsync(args, CancellationToken.None);

        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public async Task Help_prints_usage_to_standard_output_and_succeeds()
    {
        var (code, output, _) = await Run(new FakePresenter(UseCaseOutcome.Success), "help");

        Assert.Equal(CliApplication.ExitOk, code);
        Assert.Contains("corpus search", output);
        Assert.Contains("corpus read", output);
        Assert.Contains("corpus list", output);
        Assert.Contains("corpus provenance", output);
    }

    [Theory]
    [InlineData]
    [InlineData("frobnicate")]
    public async Task No_command_or_an_unknown_one_is_a_bad_request(params string[] args)
    {
        var (code, output, error) = await Run(new FakePresenter(UseCaseOutcome.Success), args);

        Assert.Equal(CliApplication.ExitInvalid, code);
        Assert.Empty(output);
        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task A_bad_option_never_reaches_the_presenter()
    {
        var presenter = new FakePresenter(UseCaseOutcome.Success);

        var (code, _, error) = await Run(presenter, "search", "--nope", "q");

        Assert.Equal(CliApplication.ExitInvalid, code);
        Assert.Null(presenter.Received);
        Assert.Contains("--nope", error);
    }

    [Theory]
    [InlineData(UseCaseOutcome.Success, CliApplication.ExitOk)]
    [InlineData(UseCaseOutcome.InvalidRequest, CliApplication.ExitInvalid)]
    [InlineData(UseCaseOutcome.NotFound, CliApplication.ExitNotFound)]
    [InlineData(UseCaseOutcome.Unavailable, CliApplication.ExitUnavailable)]
    public async Task The_outcome_becomes_the_exit_code(UseCaseOutcome outcome, int expected)
    {
        var (code, _, _) = await Run(new FakePresenter(outcome), "search", "q");

        Assert.Equal(expected, code);
    }

    [Fact]
    public async Task A_result_is_printed_grep_style_and_the_summary_goes_to_standard_error()
    {
        var presenter = new FakePresenter(UseCaseOutcome.Success, view => view.ShowResult(new SearchViewModel(
            [
                new SearchHitViewModel("a.txt", string.Empty, 2, [new LineViewModel(1, "before", false), new LineViewModel(2, "hit", true)]),
                new SearchHitViewModel("b\n.txt", string.Empty, 5, [new LineViewModel(5, "ESC\u001b[31m", true)]),
            ],
            TotalMatches: 3, FilesWithMatches: 2, FilesScanned: 10, FilesSkipped: 0, Truncated: true, Elapsed: TimeSpan.FromSeconds(1.5))));

        var (_, output, error) = await Run(presenter, "search", "hit");

        string[] lines = output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal(["a.txt-1-before", "a.txt:2:hit", "--", "b\\n.txt:5:ESC\\u001b[31m"], lines);
        Assert.Contains("3 matching lines in 2 files", error);
        Assert.Contains("Showing the first 2", error);
    }

    [Fact]
    public async Task An_error_is_written_to_standard_error_only()
    {
        var presenter = new FakePresenter(UseCaseOutcome.NotFound, view => view.ShowError(new ErrorViewModel(UseCaseOutcome.NotFound, "No such scope.")));

        var (_, output, error) = await Run(presenter, "search", "q");

        Assert.Empty(output);
        Assert.Contains("corpus: No such scope.", error);
    }
}
