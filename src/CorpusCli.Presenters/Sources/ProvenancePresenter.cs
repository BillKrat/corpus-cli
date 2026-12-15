using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Presenters.Sources;

public sealed class ProvenancePresenter : IProvenancePresenter
{
    private readonly ICorpusBll _bll;

    public ProvenancePresenter(ICorpusBll bll)
    {
        _bll = bll ?? throw new ArgumentNullException(nameof(bll));
    }

    public async Task<UseCaseOutcome> PresentAsync(ProvenanceRequest request, IProvenanceView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(view);

        try
        {
            ProvenanceResponse response = await _bll.ProvenanceAsync(request, cancellationToken).ConfigureAwait(false);
            view.ShowResult(new ProvenanceViewModel(response.Path, response.Collection, ToFields(response.Provenance)));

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

    private static UseCaseOutcome Fail(IProvenanceView view, UseCaseOutcome kind, CorpusException ex)
    {
        view.ShowError(new ErrorViewModel(kind, ex.Message));

        return kind;
    }

    // Only what the sidecar states is shown; a value it leaves out is left out here, never filled in.
    private static List<ProvenanceFieldViewModel> ToFields(Provenance? p)
    {
        var fields = new List<ProvenanceFieldViewModel>();
        if (p is null)
        {
            return fields;
        }

        Add(fields, "Source", p.SourceName);
        Add(fields, "URL", p.SourceUrl);
        Add(fields, "Licence", p.License);
        Add(fields, "Licence details", p.LicenseDetails);
        Add(fields, "Attribution required", p.AttributionRequired is { } required ? (required ? "yes" : "no") : null);
        Add(fields, "Attribution", p.AttributionText);
        Add(fields, "Language", p.Language);
        Add(fields, "Downloaded", p.DateDownloaded);
        Add(fields, "Recorded in", p.SidecarPath);

        return fields;
    }

    private static void Add(List<ProvenanceFieldViewModel> fields, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            fields.Add(new ProvenanceFieldViewModel(label, value));
        }
    }
}
