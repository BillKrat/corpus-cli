namespace CorpusCli.Core.Exceptions;

/// <summary>A system fault: the corpus is not configured, missing or unreadable. Not caused by the request.</summary>
public sealed class CorpusUnavailableException : CorpusException
{
    public CorpusUnavailableException(string message)
        : base(message)
    {
    }

    public CorpusUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
