using CorpusCli.Core.Messages;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.Sources;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Cli.Tests.Support;

/// <summary>Presenters a test does not exercise; calling one fails the test.</summary>
internal sealed class UnusedSearchPresenter : ISearchPresenter
{
    public Task<UseCaseOutcome> PresentAsync(SearchRequest request, ISearchView view, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

internal sealed class UnusedReadPresenter : IReadPresenter
{
    public Task<UseCaseOutcome> PresentAsync(ReadRequest request, IReadView view, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

internal sealed class UnusedListPresenter : IListPresenter
{
    public Task<UseCaseOutcome> PresentAsync(ListRequest request, IListView view, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

internal sealed class UnusedProvenancePresenter : IProvenancePresenter
{
    public Task<UseCaseOutcome> PresentAsync(ProvenanceRequest request, IProvenanceView view, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
