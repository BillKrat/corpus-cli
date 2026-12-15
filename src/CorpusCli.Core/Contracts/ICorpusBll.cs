using CorpusCli.Core.Messages;

namespace CorpusCli.Core.Contracts;

/// <summary>Business rules for researching the corpus. Presenters call this; they never see a data layer.</summary>
public interface ICorpusBll
{
    /// <summary>Validates the request, searches, and enforces the output bounds.</summary>
    /// <exception cref="Exceptions.InvalidRequestException">The request breaks a rule; the message says which.</exception>
    /// <exception cref="Exceptions.CorpusNotFoundException">The requested scope does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken);

    /// <summary>Validates the request, reads a bounded range of lines from one document, and enforces the output bounds.</summary>
    /// <exception cref="Exceptions.InvalidRequestException">The request breaks a rule, or starts past the end of the document.</exception>
    /// <exception cref="Exceptions.CorpusNotFoundException">The document does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken);

    /// <summary>Validates the request and returns the recorded source and licence of one document, or states that they are unknown.</summary>
    /// <exception cref="Exceptions.InvalidRequestException">The request breaks a rule.</exception>
    /// <exception cref="Exceptions.CorpusNotFoundException">The document does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken);

    /// <summary>Validates the request and lists what is directly inside one corpus folder, within the output bounds.</summary>
    /// <exception cref="Exceptions.InvalidRequestException">The request breaks a rule.</exception>
    /// <exception cref="Exceptions.CorpusNotFoundException">The folder does not exist.</exception>
    /// <exception cref="Exceptions.CorpusUnavailableException">The corpus could not be read.</exception>
    Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken);
}
