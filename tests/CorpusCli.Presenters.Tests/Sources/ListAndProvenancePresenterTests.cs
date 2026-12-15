using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Sources;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Tests.Sources;

public class ListAndProvenancePresenterTests
{
    private sealed class FakeBll : ICorpusBll
    {
        public Func<ListResponse>? List { get; init; }

        public Func<ProvenanceResponse>? Provenance { get; init; }

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Provenance!());

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(List!());
    }

    private sealed class ListView : IListView
    {
        public ListViewModel? Result { get; private set; }

        public ErrorViewModel? Error { get; private set; }

        public void ShowResult(ListViewModel result) => Result = result;

        public void ShowError(ErrorViewModel error) => Error = error;
    }

    private sealed class ProvenanceView : IProvenanceView
    {
        public ProvenanceViewModel? Result { get; private set; }

        public ErrorViewModel? Error { get; private set; }

        public void ShowResult(ProvenanceViewModel result) => Result = result;

        public void ShowError(ErrorViewModel error) => Error = error;
    }

    public static TheoryData<Exception, UseCaseOutcome> Failures() => new()
    {
        { new InvalidRequestException("bad"), UseCaseOutcome.InvalidRequest },
        { new CorpusNotFoundException("gone"), UseCaseOutcome.NotFound },
        { new CorpusUnavailableException("down"), UseCaseOutcome.Unavailable },
    };

    [Fact]
    public async Task A_listing_is_passed_to_the_view_with_its_totals()
    {
        var bll = new FakeBll
        {
            List = () => new ListResponse("c", [new CorpusEntry("c/sub", "sub", true, null), new CorpusEntry("c/a.txt", "a.txt", false, 9)], 7, true),
        };
        var view = new ListView();

        UseCaseOutcome outcome = await new ListPresenter(bll).PresentAsync(new ListRequest("c"), view, CancellationToken.None);

        Assert.Equal(UseCaseOutcome.Success, outcome);
        Assert.Equal("c", view.Result!.Path);
        Assert.Equal([true, false], view.Result.Entries.Select(e => e.IsFolder));
        Assert.Equal(9, view.Result.Entries[1].SizeBytes);
        Assert.Equal(7, view.Result.TotalEntries);
        Assert.True(view.Result.Truncated);
        Assert.Null(view.Error);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Each_list_failure_becomes_an_outcome_and_a_message(Exception failure, UseCaseOutcome expected)
    {
        var view = new ListView();

        UseCaseOutcome outcome = await new ListPresenter(new FakeBll { List = () => throw failure }).PresentAsync(new ListRequest(), view, CancellationToken.None);

        Assert.Equal(expected, outcome);
        Assert.Equal(expected, view.Error!.Kind);
        Assert.Equal(failure.Message, view.Error.Message);
        Assert.Null(view.Result);
    }

    [Fact]
    public async Task Provenance_shows_only_what_the_sidecar_states_with_readable_labels()
    {
        var provenance = new Provenance("CCEL", null, "Public Domain", null, false, null, null, null, "05_ccel/_source.json");
        var bll = new FakeBll { Provenance = () => new ProvenanceResponse("05_ccel/a.txt", "05_ccel", provenance) };
        var view = new ProvenanceView();

        UseCaseOutcome outcome = await new ProvenancePresenter(bll).PresentAsync(new ProvenanceRequest("05_ccel/a.txt"), view, CancellationToken.None);

        Assert.Equal(UseCaseOutcome.Success, outcome);
        Assert.True(view.Result!.IsKnown);
        Assert.Equal(
            [
                ("Source", "CCEL"),
                ("Licence", "Public Domain"),
                ("Attribution required", "no"),
                ("Recorded in", "05_ccel/_source.json"),
            ],
            view.Result.Fields.Select(f => (f.Label, f.Value)));
    }

    [Fact]
    public async Task Provenance_the_corpus_does_not_record_has_no_fields_and_is_not_known()
    {
        var bll = new FakeBll { Provenance = () => new ProvenanceResponse("a.txt", string.Empty, null) };
        var view = new ProvenanceView();

        await new ProvenancePresenter(bll).PresentAsync(new ProvenanceRequest("a.txt"), view, CancellationToken.None);

        Assert.Empty(view.Result!.Fields);
        Assert.False(view.Result.IsKnown);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Each_provenance_failure_becomes_an_outcome_and_a_message(Exception failure, UseCaseOutcome expected)
    {
        var view = new ProvenanceView();

        UseCaseOutcome outcome = await new ProvenancePresenter(new FakeBll { Provenance = () => throw failure }).PresentAsync(new ProvenanceRequest("x"), view, CancellationToken.None);

        Assert.Equal(expected, outcome);
        Assert.Equal(failure.Message, view.Error!.Message);
        Assert.Null(view.Result);
    }
}
