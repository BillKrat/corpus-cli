using System.Diagnostics;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Listing;

public sealed class ListPresenter : IListPresenter
{
    private readonly ICorpusBll _bll;

    public ListPresenter(ICorpusBll bll)
    {
        _bll = bll ?? throw new ArgumentNullException(nameof(bll));
    }

    public async Task<UseCaseOutcome> PresentAsync(ListRequest request, IListView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(view);

        long started = Stopwatch.GetTimestamp();

        try
        {
            ListResponse response = await _bll.ListAsync(request, cancellationToken).ConfigureAwait(false);
            view.ShowResult(ToViewModel(response, Stopwatch.GetElapsedTime(started)));

            return UseCaseOutcome.Success;
        }
        catch (InvalidRequestException ex)
        {
            return Fail(view, UseCaseOutcome.InvalidRequest, ex);
        }
        catch (CorpusNotFoundException ex)
        {
            return Fail(view, UseCaseOutcome.NotFound, ex);
        }
        catch (CorpusUnavailableException ex)
        {
            return Fail(view, UseCaseOutcome.Unavailable, ex);
        }
    }

    private static UseCaseOutcome Fail(IListView view, UseCaseOutcome kind, CorpusException ex)
    {
        view.ShowError(new ErrorViewModel(kind, ex.Message));

        return kind;
    }

    private static ListViewModel ToViewModel(ListResponse response, TimeSpan elapsed) =>
        new(
            response.Path,
            response.Entries.Select(e => new EntryViewModel(e.Path, e.Name, e.IsFolder, e.SizeBytes)).ToArray(),
            response.TotalEntries,
            response.Truncated,
            elapsed);
}
