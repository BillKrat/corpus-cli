using CorpusCli.Core.Entities;

namespace CorpusCli.Core.Messages;

/// <summary>The source and licence of one document, or the plain fact that the corpus does not record them.</summary>
/// <param name="Path">Corpus-relative path of the document.</param>
/// <param name="Collection">First folder of the path; empty for a file at the corpus root.</param>
/// <param name="Provenance">What the sidecar records; null means unknown, and callers must say so rather than guess.</param>
public sealed record ProvenanceResponse(string Path, string Collection, Provenance? Provenance);
