using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.Sources;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Tests.Support;

/// <summary>Presenters that record the request and let a test decide what the view is shown.</summary>
internal sealed class FakeSearchPresenter : ISearchPresenter
{
    private readonly Action<ISearchView> _act;

    public FakeSearchPresenter(Action<ISearchView>? act = null) => _act = act ?? (_ => { });

    public SearchRequest? Received { get; private set; }

    public Task<UseCaseOutcome> PresentAsync(SearchRequest request, ISearchView view, CancellationToken cancellationToken)
    {
        Received = request;
        _act(view);

        return Task.FromResult(UseCaseOutcome.Success);
    }
}

internal sealed class FakeReadPresenter : IReadPresenter
{
    private readonly Action<IReadView> _act;

    public FakeReadPresenter(Action<IReadView>? act = null) => _act = act ?? (_ => { });

    public ReadRequest? Received { get; private set; }

    public Task<UseCaseOutcome> PresentAsync(ReadRequest request, IReadView view, CancellationToken cancellationToken)
    {
        Received = request;
        _act(view);

        return Task.FromResult(UseCaseOutcome.Success);
    }
}

internal sealed class FakeListPresenter : IListPresenter
{
    private readonly Action<IListView> _act;

    public FakeListPresenter(Action<IListView>? act = null) => _act = act ?? (_ => { });

    public ListRequest? Received { get; private set; }

    public Task<UseCaseOutcome> PresentAsync(ListRequest request, IListView view, CancellationToken cancellationToken)
    {
        Received = request;
        _act(view);

        return Task.FromResult(UseCaseOutcome.Success);
    }
}

internal sealed class FakeProvenancePresenter : IProvenancePresenter
{
    private readonly Action<IProvenanceView> _act;

    public FakeProvenancePresenter(Action<IProvenanceView>? act = null) => _act = act ?? (_ => { });

    public ProvenanceRequest? Received { get; private set; }

    public Task<UseCaseOutcome> PresentAsync(ProvenanceRequest request, IProvenanceView view, CancellationToken cancellationToken)
    {
        Received = request;
        _act(view);

        return Task.FromResult(UseCaseOutcome.Success);
    }
}
