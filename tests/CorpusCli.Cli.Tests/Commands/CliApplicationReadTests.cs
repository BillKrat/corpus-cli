using CorpusCli.Cli.Commands;
using CorpusCli.Cli.Tests.Support;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Tests.Commands;

public class CliApplicationReadTests
{
    private sealed class FakeRead : IReadPresenter
    {
        private readonly Action<IReadView> _act;
        private readonly UseCaseOutcome _outcome;

        public FakeRead(UseCaseOutcome outcome, Action<IReadView>? act = null)
        {
            _outcome = outcome;
            _act = act ?? (_ => { });
        }

        public ReadRequest? Received { get; private set; }

        public Task<UseCaseOutcome> PresentAsync(ReadRequest request, IReadView view, CancellationToken cancellationToken)
        {
            Received = request;
            _act(view);

            return Task.FromResult(_outcome);
        }
    }

    private static async Task<(int Code, string Out, string Err)> Run(FakeRead presenter, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        int code = await new CliApplication(new UnusedSearchPresenter(), presenter, new UnusedListPresenter(), new UnusedProvenancePresenter(), output, error).RunAsync(args, CancellationToken.None);

        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public async Task The_parsed_request_reaches_the_presenter()
    {
        var presenter = new FakeRead(UseCaseOutcome.Success);

        var (code, _, _) = await Run(presenter, "read", "a.txt", "--start", "7");

        Assert.Equal(CliApplication.ExitOk, code);
        Assert.Equal(new ReadRequest("a.txt", StartLine: 7), presenter.Received);
    }

    [Fact]
    public async Task A_missing_path_never_reaches_the_presenter()
    {
        var presenter = new FakeRead(UseCaseOutcome.Success);

        var (code, _, error) = await Run(presenter, "read");

        Assert.Equal(CliApplication.ExitInvalid, code);
        Assert.Null(presenter.Received);
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData(UseCaseOutcome.InvalidRequest, CliApplication.ExitInvalid)]
    [InlineData(UseCaseOutcome.NotFound, CliApplication.ExitNotFound)]
    [InlineData(UseCaseOutcome.Unavailable, CliApplication.ExitUnavailable)]
    public async Task The_outcome_becomes_the_exit_code(UseCaseOutcome outcome, int expected)
    {
        var (code, _, _) = await Run(new FakeRead(outcome), "read", "a.txt");

        Assert.Equal(expected, code);
    }

    [Fact]
    public async Task Every_line_is_printed_with_its_citation_and_the_range_goes_to_standard_error()
    {
        var presenter = new FakeRead(UseCaseOutcome.Success, view => view.ShowResult(new ReadViewModel(
            "05_ccel/a.txt",
            "05_ccel",
            [new LineViewModel(3, "alpha", false), new LineViewModel(4, "be\u001b[31mta", false)],
            TotalLines: 10,
            Truncated: false,
            Elapsed: TimeSpan.FromSeconds(0.2))));

        var (_, output, error) = await Run(presenter, "read", "05_ccel/a.txt");

        Assert.Equal(["05_ccel/a.txt:3:alpha", "05_ccel/a.txt:4:be\\u001b[31mta"], output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n'));
        Assert.Contains("Lines 3 to 4 of 10", error);
        Assert.Contains("--start 5", error);
    }

    [Fact]
    public async Task An_error_is_written_to_standard_error_only()
    {
        var presenter = new FakeRead(UseCaseOutcome.NotFound, view => view.ShowError(new ErrorViewModel(UseCaseOutcome.NotFound, "Document not found.")));

        var (_, output, error) = await Run(presenter, "read", "a.txt");

        Assert.Empty(output);
        Assert.Contains("corpus: Document not found.", error);
    }
}
