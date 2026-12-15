using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Tests.Read;

public class ReadPresenterTests
{
    private sealed class FakeBll : ICorpusBll
    {
        private readonly Func<ReadResponse> _answer;

        public FakeBll(Func<ReadResponse> answer) => _answer = answer;

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(_answer());

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingView : IReadView
    {
        public ReadViewModel? Result { get; private set; }

        public ErrorViewModel? Error { get; private set; }

        public void ShowResult(ReadViewModel result) => Result = result;

        public void ShowError(ErrorViewModel error) => Error = error;
    }

    [Fact]
    public async Task A_result_is_numbered_from_the_cited_start_and_says_where_to_continue()
    {
        var bll = new FakeBll(() => new ReadResponse(new Citation("05_ccel/a.txt", "05_ccel", 8, 9), ["h", "i"], 20, false));
        var view = new RecordingView();

        UseCaseOutcome outcome = await new ReadPresenter(bll).PresentAsync(new ReadRequest("05_ccel/a.txt"), view, CancellationToken.None);

        Assert.Equal(UseCaseOutcome.Success, outcome);
        Assert.Equal([8, 9], view.Result!.Lines.Select(l => l.Number));
        Assert.Equal("05_ccel", view.Result.Collection);
        Assert.Equal(10, view.Result.NextLine);
        Assert.Null(view.Error);
    }

    [Fact]
    public async Task The_last_line_of_a_document_has_no_next_line()
    {
        var bll = new FakeBll(() => new ReadResponse(new Citation("a.txt", string.Empty, 1, 2), ["h", "i"], 2, false));
        var view = new RecordingView();

        await new ReadPresenter(bll).PresentAsync(new ReadRequest("a.txt"), view, CancellationToken.None);

        Assert.Null(view.Result!.NextLine);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Each_failure_becomes_an_outcome_and_a_message_without_throwing(Exception failure, UseCaseOutcome expected)
    {
        var bll = new FakeBll(() => throw failure);
        var view = new RecordingView();

        UseCaseOutcome outcome = await new ReadPresenter(bll).PresentAsync(new ReadRequest("x"), view, CancellationToken.None);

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
}
