namespace CorpusCli.Core.Exceptions;

/// <summary>
/// Base of every failure that is meant to reach the user. The message is written for the user:
/// it never holds stack traces, absolute local paths or other internals.
/// </summary>
public abstract class CorpusException : Exception
{
    protected CorpusException(string message)
        : base(message)
    {
    }

    protected CorpusException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
