namespace CorpusCli.Presenters.ViewModels;

/// <summary>One labelled fact about a document's source, ready to show.</summary>
public sealed record ProvenanceFieldViewModel(string Label, string Value);

/// <summary>
/// What a view needs to show where a document came from. No fields means the corpus records nothing about it,
/// which a view must say outright rather than leave blank. Data only.
/// </summary>
public sealed record ProvenanceViewModel(string Path, string Collection, IReadOnlyList<ProvenanceFieldViewModel> Fields)
{
    public bool IsKnown => Fields.Count > 0;
}
