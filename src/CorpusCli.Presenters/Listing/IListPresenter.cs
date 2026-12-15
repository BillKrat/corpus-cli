using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Listing;

/// <summary>The list use case: one request in, one outcome out, the result shown through whichever view is passed.</summary>
public interface IListPresenter
{
    Task<UseCaseOutcome> PresentAsync(ListRequest request, IListView view, CancellationToken cancellationToken);
}
