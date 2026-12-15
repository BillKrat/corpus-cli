namespace CorpusCli.Core.Exceptions;

/// <summary>What was asked for (a folder or document) is not in the corpus.</summary>
public sealed class CorpusNotFoundException : CorpusException
{
    public CorpusNotFoundException(string message)
        : base(message)
    {
    }
}
