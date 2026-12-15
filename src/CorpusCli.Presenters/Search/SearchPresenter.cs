using System.Diagnostics;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Search;

public sealed class SearchPresenter : ISearchPresenter
{
    private readonly ICorpusBll _bll;

    public SearchPresenter(ICorpusBll bll)
    {
        _bll = bll ?? throw new ArgumentNullException(nameof(bll));
    }

    public async Task<UseCaseOutcome> PresentAsync(SearchRequest request, ISearchView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(view);

        long started = Stopwatch.GetTimestamp();

        try
        {
            SearchResponse response = await _bll.SearchAsync(request, cancellationToken).ConfigureAwait(false);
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

    private static UseCaseOutcome Fail(ISearchView view, UseCaseOutcome kind, CorpusException ex)
    {
        view.ShowError(new ErrorViewModel(kind, ex.Message));

        return kind;
    }

    private static SearchViewModel ToViewModel(SearchResponse response, TimeSpan elapsed) =>
        new(
            response.Hits.Select(ToViewModel).ToArray(),
            response.TotalMatches,
            response.FilesWithMatches,
            response.FilesScanned,
            response.FilesSkipped,
            response.Truncated,
            elapsed);

    private static SearchHitViewModel ToViewModel(SearchHit hit)
    {
        var lines = new List<LineViewModel>(hit.Before.Count + 1 + hit.After.Count);

        int number = hit.Citation.StartLine;
        foreach (string text in hit.Before)
        {
            lines.Add(new LineViewModel(number++, text, IsMatch: false));
        }

        lines.Add(new LineViewModel(number++, hit.Line, IsMatch: true));

        foreach (string text in hit.After)
        {
            lines.Add(new LineViewModel(number++, text, IsMatch: false));
        }

        return new SearchHitViewModel(hit.Citation.Path, hit.Citation.Collection, hit.MatchLine, lines);
    }
}
