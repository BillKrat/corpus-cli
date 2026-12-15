using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Sources;

/// <summary>The provenance use case: one request in, one outcome out, the result shown through whichever view is passed.</summary>
public interface IProvenancePresenter
{
    Task<UseCaseOutcome> PresentAsync(ProvenanceRequest request, IProvenanceView view, CancellationToken cancellationToken);
}
