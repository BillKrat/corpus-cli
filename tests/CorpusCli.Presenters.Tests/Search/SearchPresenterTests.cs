using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Tests.Search;

public class SearchPresenterTests
{
    private sealed class FakeBll : ICorpusBll
    {
        private readonly Func<SearchResponse> _answer;

        public FakeBll(Func<SearchResponse> answer) => _answer = answer;

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(_answer());

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingView : ISearchView
    {
        public SearchViewModel? Result { get; private set; }

        public ErrorViewModel? Error { get; private set; }

        public void ShowResult(SearchViewModel result) => Result = result;

        public void ShowError(ErrorViewModel error) => Error = error;
    }

    [Fact]
    public async Task A_result_is_flattened_to_numbered_lines_with_the_match_marked()
    {
        var hit = new SearchHit(new Citation("05_ccel/a.txt", "05_ccel", 8, 11), 9, "match", ["before"], ["after1", "after2"]);
        var bll = new FakeBll(() => new SearchResponse([hit], 1, 1, 4, 0, false));
        var view = new RecordingView();

        UseCaseOutcome outcome = await new SearchPresenter(bll).PresentAsync(new SearchRequest("match"), view, CancellationToken.None);

        Assert.Equal(UseCaseOutcome.Success, outcome);
        SearchHitViewModel shown = Assert.Single(view.Result!.Hits);
        Assert.Equal("05_ccel/a.txt", shown.Path);
        Assert.Equal([8, 9, 10, 11], shown.Lines.Select(l => l.Number));
        Assert.Equal([false, true, false, false], shown.Lines.Select(l => l.IsMatch));
        Assert.Equal(4, view.Result.FilesScanned);
        Assert.Null(view.Error);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Each_failure_becomes_an_outcome_and_a_message_without_throwing(Exception failure, UseCaseOutcome expected)
    {
        var bll = new FakeBll(() => throw failure);
        var view = new RecordingView();

        UseCaseOutcome outcome = await new SearchPresenter(bll).PresentAsync(new SearchRequest("x"), view, CancellationToken.None);

        Assert.Equal(expected, outcome);
        Assert.Equal(expected, view.Error!.Kind);
        Assert.Equal(failure.Message, view.Error.Message);
        Assert.Null(view.Result);
    }

    public static TheoryData<Exception, UseCaseOutcome> Failures() => new()
    {
        { new InvalidRequestException("bad"), UseCaseOutcome.InvalidRequest },
        { new CorpusNotFoundException("gone"), UseCaseOutcome.NotFound },
        { new CorpusUnavailableException("down"), UseCaseOutcome.Unavailable },
    };

    [Fact]
    public async Task An_unexpected_exception_is_not_swallowed_here()
    {
        var bll = new FakeBll(() => throw new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new SearchPresenter(bll).PresentAsync(new SearchRequest("x"), new RecordingView(), CancellationToken.None));
    }
}
