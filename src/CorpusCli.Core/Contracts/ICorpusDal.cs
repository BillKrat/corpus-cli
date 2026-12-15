using CorpusCli.Core.Messages;

namespace CorpusCli.Core.Contracts;

/// <summary>
/// Finds and maps corpus data. The seam that lets the corpus live in a folder of files, a search index
/// or something else without any caller changing. Only a business layer uses it.
/// </summary>
public interface ICorpusDal
{
    /// <summary>
    /// Finds matching lines for an already validated request. Returns at most
    /// <see cref="SearchRequest.MaxMatches"/> hits, ordered by path and then line number, and always
    /// reports the total number of matching lines.
    /// </summary>
    /// <exception cref="Exceptions.InvalidRequestException">The pattern cannot be run safely.</exception>
    /// <exception cref="Exceptions.CorpusNotFoundException">The requested scope does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken);
}
