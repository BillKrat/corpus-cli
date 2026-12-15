namespace CorpusCli.Core.Messages;

/// <summary>A request for the source and licence of one document.</summary>
/// <param name="Path">Corpus-relative path of the document, using "/" separators, as cited by a search.</param>
public sealed record ProvenanceRequest(string Path);
