namespace CorpusCli.Core.Entities;

/// <summary>One folder or document directly inside a corpus folder.</summary>
/// <param name="Path">Corpus-relative path using "/" separators; this is what a read or provenance request takes.</param>
/// <param name="Name">The last segment of the path.</param>
/// <param name="IsFolder">True for a folder, false for a document.</param>
/// <param name="SizeBytes">Size of a document in bytes; null for a folder.</param>
public sealed record CorpusEntry(string Path, string Name, bool IsFolder, long? SizeBytes);
