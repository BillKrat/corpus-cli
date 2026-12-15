using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Search;

/// <summary>The behaviour of the search use case. It serves any <see cref="ISearchView"/>, passed in per call.</summary>
public interface ISearchPresenter
{
    Task<UseCaseOutcome> PresentAsync(SearchRequest request, ISearchView view, CancellationToken cancellationToken);
}
