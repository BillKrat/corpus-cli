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
}
