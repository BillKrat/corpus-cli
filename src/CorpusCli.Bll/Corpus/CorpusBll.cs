using CorpusCli.Bll.Search;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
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
