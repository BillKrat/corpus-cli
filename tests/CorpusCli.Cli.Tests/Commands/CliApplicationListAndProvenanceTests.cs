using CorpusCli.Cli.Commands;
using CorpusCli.Cli.Tests.Support;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Sources;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Tests.Commands;

public class CliApplicationListAndProvenanceTests
{
    private sealed class FakeList : IListPresenter
    {
        private readonly Action<IListView> _act;
        private readonly UseCaseOutcome _outcome;

        public FakeList(UseCaseOutcome outcome, Action<IListView>? act = null)
        {
            _outcome = outcome;
            _act = act ?? (_ => { });
        }

        public ListRequest? Received { get; private set; }

        public Task<UseCaseOutcome> PresentAsync(ListRequest request, IListView view, CancellationToken cancellationToken)
        {
            Received = request;
            _act(view);

            return Task.FromResult(_outcome);
        }
    }

    private sealed class FakeProvenance : IProvenancePresenter
    {
        private readonly Action<IProvenanceView> _act;
        private readonly UseCaseOutcome _outcome;

        public FakeProvenance(UseCaseOutcome outcome, Action<IProvenanceView>? act = null)
        {
            _outcome = outcome;
            _act = act ?? (_ => { });
        }

        public ProvenanceRequest? Received { get; private set; }

        public Task<UseCaseOutcome> PresentAsync(ProvenanceRequest request, IProvenanceView view, CancellationToken cancellationToken)
        {
            Received = request;
            _act(view);

            return Task.FromResult(_outcome);
        }
    }

    private static async Task<(int Code, string Out, string Err)> Run(IListPresenter list, IProvenancePresenter provenance, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        int code = await new CliApplication(new UnusedSearchPresenter(), new UnusedReadPresenter(), list, provenance, output, error).RunAsync(args, CancellationToken.None);

        return (code, output.ToString(), error.ToString());
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    [Fact]
    public async Task The_list_request_reaches_the_presenter()
    {
        var presenter = new FakeList(UseCaseOutcome.Success);

        var (code, _, _) = await Run(presenter, new UnusedProvenancePresenter(), "list", "05_ccel", "--max", "5");

        Assert.Equal(CliApplication.ExitOk, code);
        Assert.Equal(new ListRequest("05_ccel", 5), presenter.Received);
    }

    [Fact]
    public async Task A_listing_prints_folders_with_a_slash_and_documents_with_their_size()
    {
        var presenter = new FakeList(UseCaseOutcome.Success, view => view.ShowResult(new ListViewModel(
            "c",
            [new EntryViewModel("c/sub", "sub", true, null), new EntryViewModel("c/a.txt", "a.txt", false, 12)],
            TotalEntries: 5,
            Truncated: true,
            Elapsed: TimeSpan.Zero)));

        var (_, output, error) = await Run(presenter, new UnusedProvenancePresenter(), "list", "c");

        Assert.Equal(["c/sub/", "c/a.txt\t12"], Lines(output));
        Assert.Contains("5 entries in c.", error);
        Assert.Contains("Showing the first 2", error);
    }

    [Fact]
    public async Task A_bad_list_argument_never_reaches_the_presenter()
    {
        var presenter = new FakeList(UseCaseOutcome.Success);

        var (code, _, error) = await Run(presenter, new UnusedProvenancePresenter(), "list", "a", "b");

        Assert.Equal(CliApplication.ExitInvalid, code);
        Assert.Null(presenter.Received);
        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task The_provenance_request_reaches_the_presenter_and_known_fields_are_printed()
    {
        var presenter = new FakeProvenance(UseCaseOutcome.Success, view => view.ShowResult(new ProvenanceViewModel(
            "05_ccel/a.txt",
            "05_ccel",
            [new ProvenanceFieldViewModel("Source", "CCEL"), new ProvenanceFieldViewModel("Licence", "Public Domain")])));

        var (code, output, _) = await Run(new UnusedListPresenter(), presenter, "provenance", "05_ccel/a.txt");

        Assert.Equal(CliApplication.ExitOk, code);
        Assert.Equal(new ProvenanceRequest("05_ccel/a.txt"), presenter.Received);
        Assert.Equal(["Document: 05_ccel/a.txt", "Source: CCEL", "Licence: Public Domain"], Lines(output));
    }

    [Fact]
    public async Task Unrecorded_provenance_is_reported_as_unknown_never_as_public_domain()
    {
        var presenter = new FakeProvenance(UseCaseOutcome.Success, view => view.ShowResult(new ProvenanceViewModel("a.txt", string.Empty, [])));

        var (_, output, _) = await Run(new UnusedListPresenter(), presenter, "provenance", "a.txt");

        Assert.Contains("unknown", output);
        Assert.DoesNotContain("Public Domain", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(UseCaseOutcome.InvalidRequest, CliApplication.ExitInvalid)]
    [InlineData(UseCaseOutcome.NotFound, CliApplication.ExitNotFound)]
    [InlineData(UseCaseOutcome.Unavailable, CliApplication.ExitUnavailable)]
    public async Task The_outcome_becomes_the_exit_code_for_both_commands(UseCaseOutcome outcome, int expected)
    {
        var (listCode, _, _) = await Run(new FakeList(outcome), new UnusedProvenancePresenter(), "list");
        var (provenanceCode, _, _) = await Run(new UnusedListPresenter(), new FakeProvenance(outcome), "provenance", "a.txt");

        Assert.Equal(expected, listCode);
        Assert.Equal(expected, provenanceCode);
    }

    [Fact]
    public async Task A_missing_provenance_path_never_reaches_the_presenter()
    {
        var presenter = new FakeProvenance(UseCaseOutcome.Success);

        var (code, _, error) = await Run(new UnusedListPresenter(), presenter, "provenance");

        Assert.Equal(CliApplication.ExitInvalid, code);
        Assert.Null(presenter.Received);
        Assert.NotEmpty(error);
    }
}
