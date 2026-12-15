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

    /// <summary>
    /// Reads up to <see cref="ReadRequest.LineCount"/> lines of one document from <see cref="ReadRequest.StartLine"/>, and
    /// reports how many lines the document has. A start past the end returns no lines; judging that is the business layer's job.
    /// </summary>
    /// <exception cref="Exceptions.CorpusNotFoundException">The document does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken);

    /// <summary>Finds the provenance recorded for one document. A document with no record gives a response whose provenance is null.</summary>
    /// <exception cref="Exceptions.CorpusNotFoundException">The document does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken);

    /// <summary>Lists every folder and document directly inside one corpus folder: folders first, then documents, each in name order.</summary>
    /// <exception cref="Exceptions.CorpusNotFoundException">The folder does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken);
}
