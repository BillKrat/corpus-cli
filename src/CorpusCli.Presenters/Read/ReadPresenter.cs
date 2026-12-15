using System.Diagnostics;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Read;

public sealed class ReadPresenter : IReadPresenter
{
    private readonly ICorpusBll _bll;

    public ReadPresenter(ICorpusBll bll)
    {
        _bll = bll ?? throw new ArgumentNullException(nameof(bll));
    }

    public async Task<UseCaseOutcome> PresentAsync(ReadRequest request, IReadView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(view);

        long started = Stopwatch.GetTimestamp();

        try
        {
            ReadResponse response = await _bll.ReadAsync(request, cancellationToken).ConfigureAwait(false);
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

    private static UseCaseOutcome Fail(IReadView view, UseCaseOutcome kind, CorpusException ex)
    {
        view.ShowError(new ErrorViewModel(kind, ex.Message));

        return kind;
    }

    private static ReadViewModel ToViewModel(ReadResponse response, TimeSpan elapsed)
    {
        int number = response.Citation.StartLine;
        LineViewModel[] lines = response.Lines.Select(text => new LineViewModel(number++, text, IsMatch: false)).ToArray();

        return new ReadViewModel(
            response.Citation.Path,
            response.Citation.Collection,
            lines,
            response.TotalLines,
            response.Truncated,
            elapsed);
    }
}
