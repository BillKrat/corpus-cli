using CorpusCli.Bll.Listing;
using CorpusCli.Bll.Read;
using CorpusCli.Bll.Search;
using CorpusCli.Bll.Sources;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Corpus;

/// <summary>
/// Validates a request, asks the data layer for matches and keeps the result inside the character budget.
/// It never touches a file, a path or a query language: that is the data layer's job.
/// </summary>
public sealed class CorpusBll : ICorpusBll
{
    private readonly ICorpusDal _dal;

    public CorpusBll(ICorpusDal dal)
    {
        _dal = dal ?? throw new ArgumentNullException(nameof(dal));
    }

    public async Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        SearchRequestValidator.Validate(request);

        SearchResponse found = await _dal.SearchAsync(request, cancellationToken).ConfigureAwait(false);

        return FitToBudget(found, request.MaxCharacters);
    }

    public async Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ReadRequestValidator.Validate(request);

        ReadResponse found = await _dal.ReadAsync(request, cancellationToken).ConfigureAwait(false);

        if (request.StartLine > found.TotalLines)
        {
            throw new InvalidRequestException($"The document has {found.TotalLines} lines; StartLine {request.StartLine} is past the end.");
        }

        return FitToBudget(found, request.MaxCharacters);
    }

    public async Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ProvenanceRequestValidator.Validate(request);

        return await _dal.ProvenanceAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ListRequestValidator.Validate(request);

        ListResponse found = await _dal.ListAsync(request, cancellationToken).ConfigureAwait(false);

        return FitToBudget(found, request.MaxCharacters);
    }

    // Always keeps the first entry so a tiny budget never turns a real folder into an empty answer.
    private static ListResponse FitToBudget(ListResponse found, int maxCharacters)
    {
        var kept = new List<CorpusEntry>(found.Entries.Count);
        int used = 0;

        foreach (CorpusEntry entry in found.Entries)
        {
            if (kept.Count > 0 && used + entry.Path.Length > maxCharacters)
            {
                break;
            }

            kept.Add(entry);
            used += entry.Path.Length;
        }

        return kept.Count == found.Entries.Count ? found : found with { Entries = kept, Truncated = true };
    }

    // Always keeps the first line, cut if need be, so a tiny budget never turns a real line into an empty answer.
    private static ReadResponse FitToBudget(ReadResponse found, int maxCharacters)
    {
        var kept = new List<string>(found.Lines.Count);
        int used = 0;
        bool cut = false;

        foreach (string line in found.Lines)
        {
            if (used + line.Length > maxCharacters)
            {
                if (kept.Count == 0)
                {
                    kept.Add(line[..maxCharacters] + "…");
                }

                cut = true;
                break;
            }

            kept.Add(line);
            used += line.Length;
        }

        if (!cut && kept.Count == found.Lines.Count)
        {
            return found;
        }

        Citation citation = found.Citation with { EndLine = found.Citation.StartLine + kept.Count - 1 };

        return found with { Citation = citation, Lines = kept, Truncated = true };
    }

    // Always keeps the first hit so a tiny budget never turns a real match into an empty answer.
    private static SearchResponse FitToBudget(SearchResponse found, int maxCharacters)
    {
        var kept = new List<SearchHit>(found.Hits.Count);
        int used = 0;

        foreach (SearchHit hit in found.Hits)
        {
            int size = SizeOf(hit);
            if (kept.Count > 0 && used + size > maxCharacters)
            {
                break;
            }

            kept.Add(hit);
            used += size;
        }

        bool truncated = found.Truncated || kept.Count < found.Hits.Count;

        return found with { Hits = kept, Truncated = truncated };
    }

    private static int SizeOf(SearchHit hit) =>
        hit.Citation.Path.Length + hit.Line.Length + hit.Before.Sum(l => l.Length) + hit.After.Sum(l => l.Length);
}
