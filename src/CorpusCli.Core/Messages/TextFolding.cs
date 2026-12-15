namespace CorpusCli.Core.Messages;

/// <summary>
/// How tolerant a search is of spelling variants. Source text is never altered; folding only decides
/// whether a line matches.
/// </summary>
public enum TextFolding
{
    /// <summary>Characters must match exactly, including case and accents.</summary>
    None,

    /// <summary>
    /// Ignore case and accents, and treat ligatures and variant letters as their plain forms
    /// (for example "æ" matches "ae", the long s matches "s", a final sigma matches a medial sigma).
    /// In regular-expression searches only case is ignored.
    /// </summary>
    CaseAndDiacritics,
}
