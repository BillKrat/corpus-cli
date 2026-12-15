using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Read;

/// <summary>The read use case: one request in, one outcome out, the result shown through whichever view is passed.</summary>
public interface IReadPresenter
{
    Task<UseCaseOutcome> PresentAsync(ReadRequest request, IReadView view, CancellationToken cancellationToken);
}
