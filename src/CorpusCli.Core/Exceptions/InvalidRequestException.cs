namespace CorpusCli.Core.Exceptions;

/// <summary>The request breaks a rule. The caller can fix it and try again.</summary>
public sealed class InvalidRequestException : CorpusException
{
    public InvalidRequestException(string message)
        : base(message)
    {
    }
}
